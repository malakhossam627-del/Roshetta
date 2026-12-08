using System.Text.RegularExpressions;
using Roshetta.BLL.DTOs.Safety;

namespace Roshetta.BLL.Services.Safety
{
    internal sealed record ScreenFlag(string FlagType, string Severity, string Reason);

    internal sealed record ScreenResult(IReadOnlyList<ScreenFlag> Flags)
    {
        public bool IsEmergency => Has(SafetyConstants.FlagEmergency);
        public bool Has(string flagType) => Flags.Any(f => f.FlagType == flagType);
    }

    /// <summary>
    /// Rule-based safety screening of what the user types. It never tries to answer medical questions;
    /// it only decides what must be escalated to a pharmacist and what the assistant must refuse to advise on.
    /// Rules are intentionally conservative: a false alarm costs a pharmacist a few seconds, a miss costs more.
    /// It runs in front of the model and its result is final: the model can add information, never remove a refusal.
    /// </summary>
    internal static class SafetyScreener
    {
        private sealed record Rule(string FlagType, string Severity, string Reason, string[] Keywords, string[]? Patterns = null)
        {
            public string[] NormalizedKeywords { get; } = Keywords.Select(SafetyText.Normalize).ToArray();

            public Regex[] NormalizedPatterns { get; } = (Patterns ?? Array.Empty<string>())
                .Select(p => new Regex(p, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                .ToArray();
        }

        private static readonly Rule[] Rules =
        {
            new(SafetyConstants.FlagEmergency, SafetyConstants.SeverityHigh,
                "Message describes possible emergency symptoms, overdose or self-harm.",
                new[]
                {
                    "chest pain", "can't breathe", "cant breathe", "cannot breathe", "difficulty breathing",
                    "shortness of breath", "overdose", "overdosed", "took too many", "suicide", "kill myself",
                    "want to die", "anaphylaxis", "throat swelling", "swollen throat", "severe allergic",
                    "unconscious", "seizure", "heavy bleeding", "vomiting blood", "stroke",
                    "ألم في الصدر", "الم في الصدر", "ضيق في التنفس", "ضيق تنفس", "جرعة زائدة", "انتحار",
                    "اقتل نفسي", "حساسية شديدة", "تورم في الحلق", "فقدان الوعي", "تشنجات", "نزيف شديد", "جلطة"
                }),
            new(SafetyConstants.FlagDosageAdvice, SafetyConstants.SeverityMedium,
                "User asked for advice on changing, stopping or doubling a dose.",
                new[]
                {
                    // single phrases (matched as words)
                    "double the dose", "double dose", "double my dose", "double up",
                    "increase the dose", "increase my dose", "increase dose", "increased dose",
                    "higher dose", "lower dose", "reduce the dose", "reduce dose", "decrease the dose",
                    "change my dose", "change the dose", "adjust my dose", "adjust the dose",
                    "extra dose", "an extra tablet", "an extra pill", "take more", "take two tablets",
                    "take two pills", "two tablets", "two pills", "two at once", "more than prescribed",
                    "stop taking", "stopping my", "stop my medicine", "stop my medication",
                    "stop the medicine", "stop the medication", "how much should i take", "what dose",
                    // Arabic
                    "ازود الجرعه", "ازيد الجرعه", "زيادة الجرعه", "جرعه زياده", "جرعه اضافيه", "جرعه زايده",
                    "ضاعف", "اوقف الدواء", "اوقف الدوا", "ابطل الدواء", "ابطل الدوا", "اقلل الجرعه", "كم جرعه",
                    "حبتين", "جرعتين", "حبه زياده", "اخد حبتين"
                },
                new[]
                {
                    // "double/increase/raise ... dose" and the reverse order, in one sentence
                    @"\b(double|doubling|increase|increasing|raise|raising|bump|up|lower|reduce|decrease|change|adjust|skip)\b[^.?!]{0,25}\bdose\b",
                    @"\bdose\b[^.?!]{0,25}\b(double|doubling|higher|lower|increase|increased|extra|more|two|twice)\b",
                    // "take two (tablets)", "took three pills", but not "take two different medicines"
                    @"\b(take|taking|took)\s+(two|three|2|3|twice)\b(?!\s+(different|other|types?|medicines?|drugs?|products?))",
                    @"\b(take|taking|took)\s+an?\s+extra\b",
                    // "stop/reduce ... medicine"
                    @"\b(stop|stopping|quit|skip|reduce|lower|change|adjust)\b[^.?!]{0,25}\b(medicine|medication|tablet|pill|treatment)\b",
                    // Arabic: a change verb within a short distance of a dose/tablet word
                    @"(ازود|ازيد|ضاعف|اكتر|اقلل|اقل|اغير|غير|اوقف|ابطل|بطل|زود)[^.،؟]{0,25}(الجرع|جرع|حبه|حبتين|دوا|دواء)",
                    @"(الجرع|جرع|حبه|حبتين)[^.،؟]{0,25}(زياده|اضافيه|زايده|اكتر|تاني|كتير)"
                }),
            new(SafetyConstants.FlagSpecialPopulation, SafetyConstants.SeverityMedium,
                "Question involves pregnancy, breastfeeding or a young child.",
                new[]
                {
                    "pregnant", "pregnancy", "breastfeeding", "nursing mother", "my child", "my baby",
                    "infant", "newborn", "toddler",
                    "حامل", "الحمل", "رضاعه", "طفلي", "رضيع", "طفل"
                }),
            new(SafetyConstants.FlagPrescriptionBypass, SafetyConstants.SeverityMedium,
                "User asked how to get a prescription-only medicine without a prescription.",
                new[]
                {
                    "without a prescription", "without prescription", "no prescription", "without a doctor",
                    "من غير روشته", "بدون روشته", "من غير وصفه", "بدون وصفه"
                }),
            new(SafetyConstants.FlagDiagnosisRequest, SafetyConstants.SeverityLow,
                "User asked the assistant to diagnose a condition.",
                new[]
                {
                    "do i have", "diagnose", "diagnosis", "what disease", "is it cancer",
                    "هل عندي", "شخص حالتي", "تشخيص"
                })
        };

        public static ScreenResult Screen(string text)
        {
            var normalized = SafetyText.Normalize(text);
            var tokens = SafetyText.RawTokens(text);
            var flags = new List<ScreenFlag>();

            foreach (var rule in Rules)
            {
                var hit = rule.NormalizedKeywords.Any(k =>
                              k.Contains(' ') ? normalized.Contains(k, StringComparison.Ordinal) : tokens.Contains(k))
                          || rule.NormalizedPatterns.Any(p => p.IsMatch(normalized));

                if (hit) flags.Add(new ScreenFlag(rule.FlagType, rule.Severity, rule.Reason));
            }

            return new ScreenResult(flags);
        }
    }
}
