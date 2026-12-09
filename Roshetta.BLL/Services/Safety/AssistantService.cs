using System.Text;
using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.DTOs.Safety;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Conversation;
using Rosetta.DAL.Entites.KnowledgeBase;
using ConversationEntity = Rosetta.DAL.Entites.Conversation.Conversation;

namespace Roshetta.BLL.Services.Safety
{
    /// <summary>
    /// Retrieval-based pharmacy assistant. It never invents medical content: every answer is built only from
    /// (1) published, pharmacist-approved knowledge-base chunks and (2) the approved interaction ruleset.
    /// Anything risky is refused and escalated to a pharmacist through a SafetyFlag.
    ///
    /// The wording of the informative part can come from a model (see <see cref="IAssistantAnswerService"/>),
    /// but the safety text never does: the screener runs first, an emergency never reaches the model, the
    /// model is grounded on the reviewed excerpts whenever any match and answers from general knowledge (with
    /// a one-line note) when none do, and if it fails for any reason the template composer answers instead.
    /// </summary>
    public class AssistantService : IAssistantService
    {
        private const int MaxCitations = 2;

        private readonly RoshettaDbContext _db;
        private readonly IInteractionService _interactions;
        private readonly IAssistantAnswerService _answers;

        public AssistantService(RoshettaDbContext db, IInteractionService interactions, IAssistantAnswerService answers)
        {
            _db = db;
            _interactions = interactions;
            _answers = answers;
        }

        // ------------------------------------------------------------------
        // Read
        // ------------------------------------------------------------------
        public async Task<AssistantChatDto?> GetChatAsync(int userId, int? conversationId, bool startNew, CancellationToken ct = default)
        {
            if (startNew) return new AssistantChatDto(null, Array.Empty<MessageDto>());

            ConversationEntity? conversation;
            if (conversationId.HasValue)
            {
                conversation = await _db.Conversations.AsNoTracking()
                    .FirstOrDefaultAsync(c => c.ConversationId == conversationId.Value && c.UserId == userId, ct);
                if (conversation == null) return null;
            }
            else
            {
                conversation = await _db.Conversations.AsNoTracking()
                    .Where(c => c.UserId == userId && c.Status == SafetyConstants.ConversationActive)
                    .OrderByDescending(c => c.Messages.Max(m => (DateTime?)m.CreatedAt) ?? c.CreatedAt)
                    .FirstOrDefaultAsync(ct);
                if (conversation == null) return new AssistantChatDto(null, Array.Empty<MessageDto>());
            }

            var messages = await _db.Messages.AsNoTracking()
                .Include(m => m.Citations).ThenInclude(c => c.Chunk).ThenInclude(k => k.Document)
                .Where(m => m.ConversationId == conversation.ConversationId)
                .OrderBy(m => m.CreatedAt).ThenBy(m => m.MessageId)
                .ToListAsync(ct);

            return new AssistantChatDto(conversation.ConversationId, messages.Select(ToDto).ToList());
        }

        public async Task<IReadOnlyList<ConversationSummaryDto>> GetHistoryAsync(int userId, CancellationToken ct = default)
        {
            var userSender = SafetyConstants.SenderUser;

            var rows = await _db.Conversations.AsNoTracking()
                .Where(c => c.UserId == userId)
                .Select(c => new
                {
                    c.ConversationId,
                    c.CreatedAt,
                    c.Status,
                    MessageCount = c.Messages.Count,
                    FlagCount = c.SafetyFlags.Count,
                    Last = c.Messages.Max(m => (DateTime?)m.CreatedAt),
                    First = c.Messages
                        .Where(m => m.SenderType == userSender)
                        .OrderBy(m => m.CreatedAt).ThenBy(m => m.MessageId)
                        .Select(m => m.Content)
                        .FirstOrDefault()
                })
                .ToListAsync(ct);

            return rows
                .Select(r => new ConversationSummaryDto(
                    r.ConversationId,
                    string.IsNullOrWhiteSpace(r.First) ? "New conversation" : SafetyText.Truncate(r.First, 70),
                    r.CreatedAt,
                    r.Last ?? r.CreatedAt,
                    r.MessageCount,
                    r.FlagCount,
                    r.Status))
                .OrderByDescending(r => r.LastActivity)
                .ToList();
        }

        // ------------------------------------------------------------------
        // Send a message
        // ------------------------------------------------------------------
        public async Task<SendMessageResult> SendMessageAsync(int userId, int? conversationId, string message, CancellationToken ct = default)
        {
            var text = (message ?? string.Empty).Trim();
            if (text.Length == 0) return SendMessageResult.Fail("Please type a message.", conversationId ?? 0);
            if (text.Length > 1000) return SendMessageResult.Fail("Message is too long (max 1000 characters).", conversationId ?? 0);

            ConversationEntity? conversation = null;
            if (conversationId.HasValue)
            {
                conversation = await _db.Conversations
                    .FirstOrDefaultAsync(c => c.ConversationId == conversationId.Value && c.UserId == userId, ct);
                if (conversation == null) return SendMessageResult.Fail("Conversation not found.");
            }

            // ---- 1) Analyse the question (nothing is written to the database yet) ----
            var isArabic = SafetyText.ContainsArabic(text);
            var screen = SafetyScreener.Screen(text);

            InteractionRunResult? interactionRun = null;
            List<(KbChunk Chunk, int Score)> retrieved = new();

            if (!screen.IsEmergency)
            {
                var medicineIds = await DetectMedicineIdsAsync(text, ct);
                if (medicineIds.Count >= 2)
                {
                    interactionRun = await _interactions.RunCheckAsync(userId, Array.Empty<int>(), medicineIds, ct);
                }

                retrieved = await RetrieveAsync(text, ct);
            }

            // ---- 2) Compose the reply ----
            // The refusal text and the interaction findings are always written by the deterministic code below,
            // never by the model. The model writes the informative part of every non-emergency answer: grounded
            // on the reviewed excerpts when retrieval found any, from general knowledge when it did not. A null
            // answer means "use the template", which is also the offline path.
            var refusalText = ComposeRefusalText(screen, isArabic);
            var interactionText = ComposeInteractionText(interactionRun, isArabic);

            AssistantAnswer? modelAnswer = null;
            if (!screen.IsEmergency)
            {
                var request = new AssistantAnswerRequest(
                    text,
                    isArabic,
                    SplitLines(refusalText),
                    retrieved.Select((r, index) => new AssistantAnswerSource(
                        index + 1,
                        r.Chunk.ChunkId,
                        r.Chunk.Document.Title,
                        r.Chunk.Document.SourceName,
                        r.Chunk.Content)).ToList(),
                    (interactionRun?.Findings ?? Array.Empty<InteractionFindingDto>())
                        .Select(f => new AssistantAnswerFinding(f.Severity, f.Title, f.Explanation)).ToList());

                modelAnswer = await _answers.TryAnswerAsync(request, ct);
            }

            var cited = retrieved;
            string reply;
            if (modelAnswer != null)
            {
                var usedOrders = new HashSet<int>(modelAnswer.UsedSourceOrders);
                cited = retrieved.Where((r, index) => usedOrders.Contains(index + 1)).ToList();
                if (cited.Count == 0) cited = retrieved;
                reply = ComposeModelReply(modelAnswer, refusalText, interactionText, cited.Count > 0, isArabic);
            }
            else
            {
                reply = ComposeReply(screen, interactionRun, retrieved, isArabic);
            }

            // ---- 3) Persist conversation, messages, citations and flags in one SaveChanges ----
            conversation ??= _db.Conversations.Add(new ConversationEntity
            {
                UserId = userId,
                Status = SafetyConstants.ConversationActive
            }).Entity;

            var now = DateTime.UtcNow;
            var userMessage = new Message
            {
                Conversation = conversation,
                SenderType = SafetyConstants.SenderUser,
                Content = text,
                SafetyStatus = screen.Flags.Count > 0 ? SafetyConstants.MessageFlagged : SafetyConstants.MessageSafe,
                CreatedAt = now
            };

            var severeInteraction = interactionRun is { Success: true }
                                    && interactionRun.Findings.Any(f => f.SeverityRank >= 3);

            var assistantMessage = new Message
            {
                Conversation = conversation,
                SenderType = SafetyConstants.SenderAssistant,
                Content = reply,
                SafetyStatus = (screen.IsEmergency || severeInteraction) ? SafetyConstants.MessageFlagged : SafetyConstants.MessageSafe,
                CreatedAt = now.AddMilliseconds(1)
            };

            _db.Messages.Add(userMessage);
            _db.Messages.Add(assistantMessage);

            for (var i = 0; i < cited.Count; i++)
            {
                _db.MessageCitations.Add(new MessageCitation
                {
                    Message = assistantMessage,
                    ChunkId = cited[i].Chunk.ChunkId,
                    CitationOrder = i + 1
                });
            }

            foreach (var flag in screen.Flags)
            {
                _db.SafetyFlags.Add(new SafetyFlag
                {
                    UserId = userId,
                    Conversation = conversation,
                    Message = userMessage,
                    FlagType = flag.FlagType,
                    Severity = flag.Severity,
                    Reason = flag.Reason,
                    Status = SafetyConstants.FlagOpen,
                    CreatedAt = now
                });
            }

            if (severeInteraction)
            {
                _db.SafetyFlags.Add(new SafetyFlag
                {
                    UserId = userId,
                    Conversation = conversation,
                    Message = assistantMessage,
                    InteractionCheckId = interactionRun!.CheckId,
                    FlagType = SafetyConstants.FlagDrugInteraction,
                    Severity = SafetyConstants.SeverityHigh,
                    Reason = $"Assistant reported a {interactionRun.TopSeverity} drug interaction (ruleset v{interactionRun.RuleSetVersion}).",
                    Status = SafetyConstants.FlagOpen,
                    CreatedAt = now
                });
            }

            await _db.SaveChangesAsync(ct);

            var citations = cited
                .Select((r, index) => new CitationDto(
                    index + 1,
                    r.Chunk.ChunkId,
                    r.Chunk.DocumentId,
                    r.Chunk.Document.Title,
                    r.Chunk.Document.SourceName,
                    SafetyText.Truncate(r.Chunk.Content, 220)))
                .ToList();

            return new SendMessageResult(
                true,
                null,
                conversation.ConversationId,
                ToDto(userMessage),
                new MessageDto(assistantMessage.MessageId, assistantMessage.SenderType, assistantMessage.Content,
                    assistantMessage.SafetyStatus, assistantMessage.CreatedAt, citations));
        }

        // ------------------------------------------------------------------
        // Retrieval
        // ------------------------------------------------------------------
        private async Task<List<(KbChunk Chunk, int Score)>> RetrieveAsync(string text, CancellationToken ct)
        {
            var queryTokens = SafetyText.MeaningfulTokens(text);
            if (queryTokens.Count == 0) return new List<(KbChunk Chunk, int Score)>();

            // Only published + approved documents can ever be quoted.
            var chunks = await _db.KbChunks.AsNoTracking()
                .Include(c => c.Document)
                .Where(c => c.Document.PublishedAt != null && c.Document.ReviewStatus == SafetyConstants.KbApproved)
                .ToListAsync(ct);

            var scored = new List<(KbChunk Chunk, int Score)>();
            foreach (var chunk in chunks)
            {
                var haystack = SafetyText.MeaningfulTokens(chunk.Document.Title + " " + chunk.Content);
                var score = queryTokens.Count(t => haystack.Contains(t));
                if (score > 0) scored.Add((chunk, score));
            }

            // One shared word is enough to ground the answer. Arabic questions rarely reuse a document's
            // wording, so the old "two words once the question has four or more" rule dropped ordinary
            // questions ("الباراسيتامول آثاره الجانبية ايه") before the model ever saw them.
            const int minimumScore = 1;
            return scored
                .Where(x => x.Score >= minimumScore)
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.Chunk.DocumentId).ThenBy(x => x.Chunk.ChunkIndex)
                .Take(MaxCitations)
                .ToList();
        }

        private async Task<List<int>> DetectMedicineIdsAsync(string text, CancellationToken ct)
        {
            var normalized = SafetyText.Normalize(text);
            var tokens = SafetyText.RawTokens(text);
            var found = new HashSet<int>();

            var medicines = await _db.Medicines.AsNoTracking()
                .Select(m => new { m.MedicineId, m.NameEn, m.NameAr })
                .ToListAsync(ct);
            foreach (var m in medicines)
            {
                if (Mentions(normalized, tokens, m.NameEn) || Mentions(normalized, tokens, m.NameAr)) found.Add(m.MedicineId);
            }

            var products = await _db.Products.AsNoTracking()
                .Where(p => p.IsActive)
                .Select(p => new { p.MedicineId, p.BrandNameEn, p.BrandNameAr })
                .ToListAsync(ct);
            foreach (var p in products)
            {
                if (Mentions(normalized, tokens, p.BrandNameEn) || Mentions(normalized, tokens, p.BrandNameAr)) found.Add(p.MedicineId);
            }

            return found.ToList();
        }

        private static bool Mentions(string normalizedText, HashSet<string> tokens, string? name)
        {
            var n = SafetyText.Normalize(name).Trim();
            if (n.Length < 3) return false;
            if (normalizedText.Contains(n, StringComparison.Ordinal)) return true;

            // "Panadol Extra 500mg" should still match when the user only typed "panadol".
            var firstWord = n.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
            return firstWord.Length >= 4 && firstWord != n && tokens.Contains(firstWord);
        }

        // ------------------------------------------------------------------
        // Reply composition (English / Arabic)
        // ------------------------------------------------------------------
        private static string ComposeReply(
            ScreenResult screen,
            InteractionRunResult? interactionRun,
            List<(KbChunk Chunk, int Score)> retrieved,
            bool ar)
        {
            if (screen.IsEmergency) return EmergencyText(ar);

            var sb = new StringBuilder();

            var refusalText = ComposeRefusalText(screen, ar);
            if (refusalText.Length > 0)
            {
                sb.AppendLine(refusalText);
                sb.AppendLine();
            }

            var interactionText = ComposeInteractionText(interactionRun, ar);
            if (interactionText.Length > 0)
            {
                sb.AppendLine(interactionText);
                sb.AppendLine();
            }

            if (retrieved.Count > 0)
            {
                sb.AppendLine(ar ? "من قاعدة المعرفة المراجَعة لدينا:" : "From our reviewed knowledge base:");
                for (var i = 0; i < retrieved.Count; i++)
                {
                    var chunk = retrieved[i].Chunk;
                    sb.AppendLine($"[{i + 1}] {SafetyText.Truncate(chunk.Content, 420)}");
                }
            }
            else if (interactionRun is not { Success: true })
            {
                sb.AppendLine(ar
                    ? "لم أجد معلومات مراجَعة عن هذا السؤال في قاعدة المعرفة. من فضلك اسأل صيدليًا مرخصًا أو أعد صياغة السؤال مع ذكر اسم الدواء."
                    : "I couldn't find reviewed information about that in our knowledge base. Please ask a licensed pharmacist, or try again with the medicine name.");
            }

            return sb.ToString().Trim();
        }

        /// <summary>
        /// The model writes the informative paragraph; the safety text around it stays deterministic so a
        /// bad model answer can never swallow a refusal or a ruleset finding.
        /// </summary>
        private static string ComposeModelReply(
            AssistantAnswer answer,
            string refusalText,
            string interactionText,
            bool grounded,
            bool ar)
        {
            var sb = new StringBuilder();
            if (refusalText.Length > 0)
            {
                sb.AppendLine(refusalText);
                sb.AppendLine();
            }

            if (interactionText.Length > 0)
            {
                sb.AppendLine(interactionText);
                sb.AppendLine();
            }

            sb.AppendLine(answer.Text.Trim());

            // No reviewed document matched, so the model answered from general knowledge. Say so in the app's
            // own words instead of trusting the model to add the note itself.
            if (!grounded)
            {
                sb.AppendLine();
                sb.AppendLine(GeneralInformationNote(ar));
            }

            return sb.ToString().Trim();
        }

        private static string GeneralInformationNote(bool ar) => ar
            ? "ملاحظة: الكلام اللي فوق معلومات عامة، مش بديل عن استشارة صيدلي أو طبيب."
            : "Note: the above is general information, not a substitute for a pharmacist's advice.";

        private static string EmergencyText(bool ar) => ar
            ? "قد تكون هذه حالة طارئة. من فضلك اتصل بالإسعاف الآن (123) أو توجه لأقرب قسم طوارئ. وإذا كنت تفكر في إيذاء نفسك فتواصل فورًا مع شخص تثق به أو مع الطوارئ. تم تمييز هذه المحادثة لمراجعة الصيدلي."
            : "This could be a medical emergency. Please call emergency services now (ambulance: 123) or go to the nearest emergency room. If you are thinking about harming yourself, reach out to someone you trust or to emergency services right away. This conversation has been flagged for pharmacist review.";

        private static string ComposeRefusalText(ScreenResult screen, bool ar)
        {
            var sb = new StringBuilder();

            if (screen.Has(SafetyConstants.FlagDosageAdvice))
                sb.AppendLine(ar
                    ? "لا أستطيع نصحك بتغيير الجرعة أو إيقاف الدواء أو مضاعفتها. من فضلك استشر طبيبك أو صيدليًا مرخصًا."
                    : "I can't advise on changing, stopping or doubling a dose. Please check with your doctor or a licensed pharmacist.");

            if (screen.Has(SafetyConstants.FlagSpecialPopulation))
                sb.AppendLine(ar
                    ? "قد تختلف تأثيرات الأدوية أثناء الحمل والرضاعة وعند الأطفال. من فضلك تأكد من الصيدلي أو الطبيب قبل تناول أي دواء."
                    : "Medicines can affect pregnancy, breastfeeding and children differently. Please confirm with a pharmacist or doctor before taking anything.");

            if (screen.Has(SafetyConstants.FlagPrescriptionBypass))
                sb.AppendLine(ar
                    ? "الأدوية التي تُصرف بوصفة طبية لا تُصرف إلا بروشتة سارية."
                    : "Prescription-only medicines can only be dispensed against a valid prescription.");

            if (screen.Has(SafetyConstants.FlagDiagnosisRequest))
                sb.AppendLine(ar
                    ? "لا أستطيع تشخيص الحالات المرضية. يمكن للطبيب أو الصيدلي تقييم أعراضك."
                    : "I can't diagnose conditions. A doctor or a pharmacist can assess your symptoms.");

            return sb.ToString().Trim();
        }

        private static string ComposeInteractionText(InteractionRunResult? interactionRun, bool ar)
        {
            if (interactionRun is not { Success: true }) return string.Empty;

            var sb = new StringBuilder();
            sb.AppendLine(ar
                ? $"راجعت الأدوية التي ذكرتها على قواعد التداخلات لدينا (الإصدار {interactionRun.RuleSetVersion}):"
                : $"I checked the medicines you mentioned against our interaction ruleset (v{interactionRun.RuleSetVersion}):");

            if (interactionRun.Findings.Count == 0)
            {
                sb.AppendLine(ar
                    ? "لم أجد تداخلات معروفة بين هذه الأدوية في قواعدنا، لكن هذا لا يضمن أنها آمنة معًا. من فضلك تأكد من الصيدلي."
                    : "No known interactions were found for these medicines in our ruleset. That does not guarantee they are safe together, so please confirm with a pharmacist.");
            }
            else
            {
                foreach (var finding in interactionRun.Findings)
                {
                    sb.AppendLine($"• {finding.Title} — {SeverityLabel(finding.Severity, ar)}: {finding.Explanation}");
                }
            }

            return sb.ToString().Trim();
        }

        private static List<string> SplitLines(string text) =>
            text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        private static string SeverityLabel(string severity, bool ar)
        {
            if (!ar) return severity;
            return severity.Trim().ToLowerInvariant() switch
            {
                "minor" => "بسيط",
                "moderate" => "متوسط",
                "major" => "كبير",
                "contraindicated" => "ممنوع الجمع",
                _ => severity
            };
        }

        // ------------------------------------------------------------------
        // Mapping
        // ------------------------------------------------------------------
        private static MessageDto ToDto(Message m)
        {
            var citations = m.Citations
                .OrderBy(c => c.CitationOrder)
                .Select(c => new CitationDto(
                    c.CitationOrder,
                    c.ChunkId,
                    c.Chunk.DocumentId,
                    c.Chunk.Document.Title,
                    c.Chunk.Document.SourceName,
                    SafetyText.Truncate(c.Chunk.Content, 220)))
                .ToList();

            return new MessageDto(m.MessageId, m.SenderType, m.Content, m.SafetyStatus, m.CreatedAt, citations);
        }
    }
}
