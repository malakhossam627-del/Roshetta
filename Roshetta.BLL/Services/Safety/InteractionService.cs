using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.DTOs.Safety;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Catalog;
using Rosetta.DAL.Entites.Interaction;
using Rosetta.DAL.Entites.Plan;
using InteractionEntity = Rosetta.DAL.Entites.Interaction.Interaction;

namespace Roshetta.BLL.Services.Safety
{
    public class InteractionService : IInteractionService
    {
        private readonly RoshettaDbContext _db;

        public InteractionService(RoshettaDbContext db)
        {
            _db = db;
        }

        // ------------------------------------------------------------------
        // Check form data
        // ------------------------------------------------------------------
        public async Task<InteractionCheckPageModel> GetCheckPageAsync(int userId, CancellationToken ct = default)
        {
            var planRows = await _db.PlanItems.AsNoTracking()
                .Where(pi => pi.IsActive && pi.Plan.UserId == userId && pi.Plan.Status == "Active")
                .OrderBy(pi => pi.Plan.PlanName).ThenBy(pi => pi.Medicine.NameEn)
                .Select(pi => new
                {
                    pi.PlanItemId,
                    pi.MedicineId,
                    pi.MedicineNameEntered,
                    MedicineName = pi.Medicine.NameEn,
                    pi.DoseAmount,
                    pi.DoseUnit,
                    pi.Plan.PlanName
                })
                .ToListAsync(ct);

            var planItems = planRows
                .Select(r => new PlanItemOptionDto(
                    r.PlanItemId,
                    r.MedicineId,
                    r.MedicineNameEntered ?? r.MedicineName,
                    r.DoseAmount.HasValue ? $"{r.DoseAmount.Value:0.##} {r.DoseUnit}".Trim() : null,
                    r.PlanName))
                .ToList();

            var medicines = await _db.Medicines.AsNoTracking()
                .OrderBy(m => m.NameEn)
                .Select(m => new MedicineOptionDto(m.MedicineId, m.NameEn, m.NameAr, m.PrescriptionType))
                .ToListAsync(ct);

            return new InteractionCheckPageModel
            {
                PlanItems = planItems,
                Medicines = medicines,
                // Plan medicines start ticked: that is what most people want to check.
                Input = new InteractionCheckInput { PlanItemIds = planItems.Select(p => p.PlanItemId).ToList() }
            };
        }

        // ------------------------------------------------------------------
        // Run a check
        // ------------------------------------------------------------------
        public async Task<InteractionRunResult> RunCheckAsync(
            int userId,
            IReadOnlyCollection<int> planItemIds,
            IReadOnlyCollection<int> medicineIds,
            CancellationToken ct = default)
        {
            planItemIds ??= Array.Empty<int>();
            medicineIds ??= Array.Empty<int>();

            // 1) Work out which medicines are being checked (plan items first, then extra medicines).
            var selections = new List<(int MedicineId, int? PlanItemId, string Name)>();

            if (planItemIds.Count > 0)
            {
                var wantedPlanIds = planItemIds.Distinct().ToList();
                var planItems = await _db.PlanItems.AsNoTracking()
                    .Include(pi => pi.Medicine)
                    .Where(pi => wantedPlanIds.Contains(pi.PlanItemId) && pi.Plan.UserId == userId)
                    .ToListAsync(ct);

                foreach (var pi in planItems)
                {
                    if (selections.Any(s => s.MedicineId == pi.MedicineId)) continue;
                    selections.Add((pi.MedicineId, pi.PlanItemId, pi.MedicineNameEntered ?? pi.Medicine.NameEn));
                }
            }

            var extraIds = medicineIds.Distinct().Where(id => selections.All(s => s.MedicineId != id)).ToList();
            if (extraIds.Count > 0)
            {
                var extraMedicines = await _db.Medicines.AsNoTracking()
                    .Where(m => extraIds.Contains(m.MedicineId))
                    .ToListAsync(ct);
                foreach (var m in extraMedicines)
                {
                    selections.Add((m.MedicineId, null, m.NameEn));
                }
            }

            if (selections.Count < 2)
            {
                return InteractionRunResult.Fail("Select at least two different medicines to check.");
            }

            // 2) Latest approved ruleset.
            var ruleset = await _db.InteractionRulesets
                .Where(r => r.Status == SafetyConstants.RulesetApproved)
                .OrderByDescending(r => r.ApprovedAt)
                .ThenByDescending(r => r.RuleSetId)
                .FirstOrDefaultAsync(ct);

            if (ruleset == null)
            {
                return InteractionRunResult.Fail("No approved interaction ruleset is available yet. Please ask a pharmacist.");
            }

            // 3) Ingredients of each medicine, then every rule that touches two of those ingredients.
            var medicineIdList = selections.Select(s => s.MedicineId).ToList();
            var medicineIngredients = await _db.MedicineIngredients.AsNoTracking()
                .Where(mi => medicineIdList.Contains(mi.MedicineId))
                .Select(mi => new { mi.MedicineId, mi.IngredientId })
                .ToListAsync(ct);

            var ingredientsByMedicine = medicineIngredients
                .GroupBy(x => x.MedicineId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.IngredientId).ToHashSet());

            var allIngredientIds = medicineIngredients.Select(x => x.IngredientId).Distinct().ToList();

            var interactions = allIngredientIds.Count == 0
                ? new List<InteractionEntity>()
                : await _db.Interactions
                    .Include(i => i.IngredientA)
                    .Include(i => i.IngredientB)
                    .Where(i => i.RuleSetId == ruleset.RuleSetId
                                && allIngredientIds.Contains(i.IngredientAId)
                                && allIngredientIds.Contains(i.IngredientBId))
                    .ToListAsync(ct);

            // 4) Build the check (one graph, one SaveChanges).
            var check = new InteractionCheck
            {
                UserId = userId,
                RuleSetId = ruleset.RuleSetId,
                ConsentId = await FindConsentIdAsync(userId, ct),
                CheckedAt = DateTime.UtcNow
            };

            var items = new List<(InteractionCheckItem Entity, int MedicineId, string Name)>();
            foreach (var s in selections)
            {
                var item = new InteractionCheckItem
                {
                    MedicineId = s.MedicineId,
                    PlanItemId = s.PlanItemId,
                    EnteredName = s.Name
                };

                if (ingredientsByMedicine.TryGetValue(s.MedicineId, out var ingredientIds))
                {
                    foreach (var ingredientId in ingredientIds)
                    {
                        item.Ingredients.Add(new CheckItemIngredient { IngredientId = ingredientId });
                    }
                }

                check.CheckItems.Add(item);
                items.Add((item, s.MedicineId, s.Name));
            }

            var seen = new HashSet<(int InteractionId, int LowMedicine, int HighMedicine)>();
            foreach (var interaction in interactions)
            {
                foreach (var x in items)
                {
                    foreach (var y in items)
                    {
                        if (x.MedicineId == y.MedicineId) continue;

                        var hasA = ingredientsByMedicine.TryGetValue(x.MedicineId, out var xIngredients)
                                   && xIngredients.Contains(interaction.IngredientAId);
                        var hasB = ingredientsByMedicine.TryGetValue(y.MedicineId, out var yIngredients)
                                   && yIngredients.Contains(interaction.IngredientBId);
                        if (!hasA || !hasB) continue;

                        var key = (interaction.InteractionId, Math.Min(x.MedicineId, y.MedicineId), Math.Max(x.MedicineId, y.MedicineId));
                        if (!seen.Add(key)) continue;

                        check.CheckResults.Add(new InteractionCheckResult
                        {
                            Interaction = interaction,
                            CheckItem = x.Entity,
                            SeveritySnapshot = interaction.Severity,
                            ExplanationSnapshot = BuildExplanation(x.Name, y.Name, interaction)
                        });
                    }
                }
            }

            var topSeverity = check.CheckResults
                .Select(r => r.SeveritySnapshot)
                .OrderByDescending(SeverityRank.Of)
                .FirstOrDefault();

            check.ResultSummary = check.CheckResults.Count == 0
                ? $"No known interactions found among {selections.Count} medicines (ruleset v{ruleset.Version})."
                : $"{check.CheckResults.Count} potential interaction(s) found among {selections.Count} medicines. Highest severity: {topSeverity ?? "Unknown"} (ruleset v{ruleset.Version}).";

            _db.InteractionChecks.Add(check);
            await _db.SaveChangesAsync(ct);

            var findings = check.CheckResults
                .Select(ToFinding)
                .OrderByDescending(f => f.SeverityRank)
                .ToList();

            return new InteractionRunResult(true, null, check.InteractionCheckId, findings.Count, topSeverity, ruleset.Version, findings);
        }

        // ------------------------------------------------------------------
        // Read a stored check
        // ------------------------------------------------------------------
        public async Task<InteractionResultDto?> GetResultAsync(int checkId, int userId, bool isStaff, CancellationToken ct = default)
        {
            var check = await _db.InteractionChecks.AsNoTracking()
                .Include(c => c.RuleSet)
                .FirstOrDefaultAsync(c => c.InteractionCheckId == checkId, ct);

            if (check == null || (check.UserId != userId && !isStaff)) return null;

            var itemEntities = await _db.InteractionCheckItems.AsNoTracking()
                .Include(i => i.Medicine)
                .Include(i => i.Ingredients).ThenInclude(ii => ii.Ingredient)
                .Where(i => i.InteractionCheckId == checkId)
                .OrderBy(i => i.CheckItemId)
                .ToListAsync(ct);

            var resultEntities = await _db.InteractionCheckResults.AsNoTracking()
                .Include(r => r.Interaction).ThenInclude(i => i.IngredientA)
                .Include(r => r.Interaction).ThenInclude(i => i.IngredientB)
                .Where(r => r.InteractionCheckId == checkId)
                .ToListAsync(ct);

            var items = itemEntities
                .Select(i => new InteractionCheckItemDto(
                    i.EnteredName ?? i.Medicine.NameEn,
                    i.Medicine.NameAr,
                    i.PlanItemId.HasValue,
                    i.Ingredients.Select(x => x.Ingredient.NameEn).OrderBy(n => n).ToList()))
                .ToList();

            var findings = resultEntities
                .Select(ToFinding)
                .OrderByDescending(f => f.SeverityRank)
                .ThenBy(f => f.Title)
                .ToList();

            return new InteractionResultDto(check.InteractionCheckId, check.CheckedAt, check.RuleSet.Version, check.ResultSummary, items, findings);
        }

        public async Task<IReadOnlyList<InteractionHistoryItemDto>> GetHistoryAsync(int userId, CancellationToken ct = default)
        {
            var rows = await _db.InteractionChecks.AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.CheckedAt)
                .Take(100)
                .Select(c => new
                {
                    c.InteractionCheckId,
                    c.CheckedAt,
                    c.ResultSummary,
                    MedicineCount = c.CheckItems.Count,
                    Severities = c.CheckResults.Select(r => r.SeveritySnapshot).ToList()
                })
                .ToListAsync(ct);

            return rows
                .Select(r => new InteractionHistoryItemDto(
                    r.InteractionCheckId,
                    r.CheckedAt,
                    r.ResultSummary,
                    r.MedicineCount,
                    r.Severities.Count,
                    r.Severities.OrderByDescending(SeverityRank.Of).FirstOrDefault()))
                .ToList();
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------
        private async Task<int?> FindConsentIdAsync(int userId, CancellationToken ct)
        {
            return await _db.ConsentRecords.AsNoTracking()
                .Where(c => c.UserId == userId && c.IsGranted && c.WithdrawnAt == null
                            && c.Purpose.ToLower().Contains("interaction"))
                .OrderByDescending(c => c.GrantedAt)
                .Select(c => (int?)c.ConsentId)
                .FirstOrDefaultAsync(ct);
        }

        private static string BuildExplanation(string medicineA, string medicineB, InteractionEntity interaction)
        {
            var parts = new List<string> { $"{medicineA} + {medicineB}." };
            if (!string.IsNullOrWhiteSpace(interaction.ClinicalEffect)) parts.Add(interaction.ClinicalEffect.Trim());
            if (!string.IsNullOrWhiteSpace(interaction.RecommendedAction))
                parts.Add("Recommended action: " + interaction.RecommendedAction.Trim());
            return string.Join(" ", parts);
        }

        internal static InteractionFindingDto ToFinding(InteractionCheckResult r)
        {
            var severity = r.SeveritySnapshot ?? "Unknown";
            return new InteractionFindingDto(
                r.ResultId,
                severity,
                SeverityRank.Of(severity),
                $"{r.Interaction.IngredientA.NameEn} + {r.Interaction.IngredientB.NameEn}",
                r.ExplanationSnapshot ?? string.Empty,
                r.Interaction.SourceReference);
        }
    }
}
