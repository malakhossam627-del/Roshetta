using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.DTOs.Safety;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Catalog;
using Rosetta.DAL.Entites.Core;
using Rosetta.DAL.Entites.Interaction;
using Rosetta.DAL.Entites.KnowledgeBase;
using InteractionEntity = Rosetta.DAL.Entites.Interaction.Interaction;

namespace Roshetta.BLL.Services.Safety
{
    /// <summary>
    /// Demo data for Module 6 (academic prototype, synthetic content). Safe to run on every start:
    /// it only creates what is missing and never touches rows other modules already seeded.
    /// </summary>
    public static class SafetyModuleSeeder
    {
        private const string DemoSourceNote = "Demo ruleset for the academic prototype - always confirm with a licensed pharmacist.";

        public static async Task SeedAsync(RoshettaDbContext db, CancellationToken ct = default)
        {
            await EnsureDemoUserAsync(db, ct);

            var ingredients = new Dictionary<string, Ingredient>(StringComparer.OrdinalIgnoreCase);
            var medicines = new Dictionary<string, Medicine>(StringComparer.OrdinalIgnoreCase);

            // (English name, Arabic name, Rx/OTC, intended use)
            var catalogue = new (string En, string Ar, string Rx, string Use)[]
            {
                ("Paracetamol", "باراسيتامول", "OTC", "Relief of mild pain and fever."),
                ("Ibuprofen", "إيبوبروفين", "OTC", "Relief of pain, fever and inflammation."),
                ("Aspirin", "أسبرين", "OTC", "Pain relief and, at low dose, blood-clot prevention."),
                ("Warfarin", "وارفارين", "Rx", "Blood thinner used to prevent clots."),
                ("Metformin", "ميتفورمين", "Rx", "Blood sugar control in type 2 diabetes."),
                ("Atorvastatin", "أتورفاستاتين", "Rx", "Lowers cholesterol."),
                ("Clarithromycin", "كلاريثروميسين", "Rx", "Antibiotic for bacterial infections."),
                ("Sildenafil", "سيلدينافيل", "Rx", "Treatment of erectile dysfunction."),
                ("Isosorbide Mononitrate", "إيزوسوربيد مونونيترات", "Rx", "Prevention of angina chest pain.")
            };

            foreach (var item in catalogue)
            {
                var ingredient = await db.Ingredients.FirstOrDefaultAsync(i => i.NameEn.ToLower() == item.En.ToLower(), ct);
                if (ingredient == null)
                {
                    ingredient = new Ingredient { NameEn = item.En, NameAr = item.Ar };
                    db.Ingredients.Add(ingredient);
                }
                ingredients[item.En] = ingredient;

                var medicine = await db.Medicines.FirstOrDefaultAsync(m => m.NameEn.ToLower() == item.En.ToLower(), ct);
                if (medicine == null)
                {
                    medicine = new Medicine
                    {
                        NameEn = item.En,
                        NameAr = item.Ar,
                        IntendedUse = item.Use,
                        PrescriptionType = item.Rx,
                        ContentStatus = "Approved",
                        ContentVersion = "1.0"
                    };
                    db.Medicines.Add(medicine);
                    medicine.MedicineIngredients.Add(new MedicineIngredient { Ingredient = ingredient });
                }
                medicines[item.En] = medicine;
            }
            await db.SaveChangesAsync(ct);

            // Link medicine -> ingredient for medicines another module created without ingredients.
            foreach (var item in catalogue)
            {
                var medicineId = medicines[item.En].MedicineId;
                var ingredientId = ingredients[item.En].IngredientId;
                var linked = await db.MedicineIngredients.AnyAsync(mi => mi.MedicineId == medicineId && mi.IngredientId == ingredientId, ct);
                if (!linked && !await db.MedicineIngredients.AnyAsync(mi => mi.MedicineId == medicineId, ct))
                {
                    db.MedicineIngredients.Add(new MedicineIngredient { MedicineId = medicineId, IngredientId = ingredientId });
                }
            }
            await db.SaveChangesAsync(ct);

            // Teammates' demo medicines (e.g. "Panadol Advance 500mg") have no ingredients yet; link them so checks work.
            var panadols = await db.Medicines.Where(m => m.NameEn.StartsWith("Panadol")).ToListAsync(ct);
            foreach (var panadol in panadols)
            {
                if (!await db.MedicineIngredients.AnyAsync(mi => mi.MedicineId == panadol.MedicineId, ct))
                {
                    db.MedicineIngredients.Add(new MedicineIngredient { MedicineId = panadol.MedicineId, IngredientId = ingredients["Paracetamol"].IngredientId });
                }
            }
            await db.SaveChangesAsync(ct);

            if (!await db.InteractionRulesets.AnyAsync(ct))
            {
                var ruleset = new InteractionRuleset
                {
                    Version = "1.0",
                    Status = SafetyConstants.RulesetApproved,
                    ApprovedAt = DateTime.UtcNow
                };

                void Rule(string a, string b, string severity, string effect, string action)
                {
                    ruleset.Interactions.Add(new InteractionEntity
                    {
                        IngredientAId = ingredients[a].IngredientId,
                        IngredientBId = ingredients[b].IngredientId,
                        Severity = severity,
                        ClinicalEffect = effect,
                        RecommendedAction = action,
                        SourceReference = DemoSourceNote
                    });
                }

                Rule("Warfarin", "Aspirin", "Major",
                    "Both reduce clotting, which raises the risk of serious bleeding.",
                    "Avoid the combination unless the prescriber has advised it, and report any unusual bleeding.");
                Rule("Warfarin", "Ibuprofen", "Major",
                    "Raises the risk of bleeding, especially from the stomach.",
                    "Avoid; ask a pharmacist for a safer pain reliever.");
                Rule("Warfarin", "Clarithromycin", "Major",
                    "The antibiotic can increase the blood-thinning effect of warfarin.",
                    "Tell the prescriber; blood clotting tests (INR) may need closer monitoring.");
                Rule("Warfarin", "Paracetamol", "Moderate",
                    "Regular use of higher paracetamol doses can increase the blood-thinning effect.",
                    "Occasional use is usually acceptable; tell your prescriber if you take it regularly.");
                Rule("Aspirin", "Ibuprofen", "Moderate",
                    "Ibuprofen may weaken the heart-protecting effect of low-dose aspirin and adds stomach irritation.",
                    "Ask a pharmacist how to space or replace the doses.");
                Rule("Atorvastatin", "Clarithromycin", "Major",
                    "The antibiotic can raise statin levels, increasing the risk of muscle damage.",
                    "Ask the prescriber whether the statin should be paused during the antibiotic course.");
                Rule("Metformin", "Ibuprofen", "Moderate",
                    "Pain relievers of this type can affect the kidneys, which may raise metformin levels.",
                    "Use the lowest dose for the shortest time and keep drinking fluids; ask a pharmacist.");
                Rule("Sildenafil", "Isosorbide Mononitrate", "Contraindicated",
                    "Can cause a dangerous drop in blood pressure.",
                    "Do not take together. Seek urgent medical help if both were taken.");

                db.InteractionRulesets.Add(ruleset);
                await db.SaveChangesAsync(ct);
            }

            if (!await db.KbDocuments.AnyAsync(ct))
            {
                AddDocument(db, "Using paracetamol safely", "Roshetta pharmacy team", "en", "1.0", true,
                    "Never take more than the maximum daily amount written on the pack, and do not take extra doses to speed up relief.\n\n" +
                    "Many cold and flu products also contain paracetamol. Read the label of every product so you do not take it twice by accident.\n\n" +
                    "Ask a pharmacist before using paracetamol regularly if you have liver problems or drink alcohol often.");

                AddDocument(db, "الاستخدام الآمن للباراسيتامول", "فريق صيدلية روشتا", "ar", "1.0", true,
                    "لا تتجاوز الجرعة القصوى اليومية المكتوبة على العبوة، ولا تتناول جرعات إضافية لتسريع تأثير الدواء.\n\n" +
                    "تحتوي كثير من أدوية البرد والإنفلونزا على الباراسيتامول، لذلك اقرأ النشرة لتجنب تناوله مرتين دون قصد.\n\n" +
                    "استشر الصيدلي قبل الاستخدام المنتظم إذا كنت تعاني من مشاكل في الكبد.");

                AddDocument(db, "Taking ibuprofen and aspirin safely", "Roshetta pharmacy team", "en", "1.0", true,
                    "Take ibuprofen or aspirin with food or milk to reduce stomach irritation.\n\n" +
                    "Avoid these medicines if you have had a stomach ulcer or kidney problems unless your doctor says otherwise.\n\n" +
                    "If you take a blood thinner such as warfarin, ask a pharmacist before using any pain reliever.");

                AddDocument(db, "What to do if you miss a dose", "Roshetta pharmacy team", "en", "1.0", true,
                    "If you miss a dose, take it as soon as you remember unless it is almost time for the next one.\n\n" +
                    "Do not take a double dose to catch up unless your doctor or pharmacist told you to.\n\n" +
                    "If you often forget doses, set a reminder in your medication plan.");

                AddDocument(db, "Storing medicines at home", "Roshetta pharmacy team", "en", "1.0", true,
                    "Keep medicines in their original packaging, away from heat, moisture and direct sunlight.\n\n" +
                    "Store them out of the reach of children and check expiry dates regularly.");

                AddDocument(db, "Finishing an antibiotic course", "Roshetta pharmacy team", "en", "0.9", false,
                    "Draft: antibiotics should be taken exactly as prescribed. This document is waiting for pharmacist review.");

                await db.SaveChangesAsync(ct);
            }
        }

        private static async Task EnsureDemoUserAsync(RoshettaDbContext db, CancellationToken ct)
        {
            if (await db.AppUsers.AnyAsync(ct)) return;

            db.AppUsers.Add(new AppUser
            {
                FullName = "Demo Customer",
                Email = "demo.customer@roshetta.local",
                PreferredLanguage = "en",
                IsActive = true
            });
            await db.SaveChangesAsync(ct);
        }

        private static void AddDocument(RoshettaDbContext db, string title, string source, string language, string version, bool published, string content)
        {
            var now = DateTime.UtcNow;
            var doc = new KbDocument
            {
                Title = title,
                SourceName = source,
                Language = language,
                Version = version,
                ReviewStatus = published ? SafetyConstants.KbApproved : SafetyConstants.KbDraft,
                ReviewedAt = published ? now : null,
                PublishedAt = published ? now : null
            };

            var pieces = KbChunker.Split(content);
            for (var i = 0; i < pieces.Count; i++)
            {
                doc.Chunks.Add(new KbChunk { ChunkIndex = i, Content = pieces[i] });
            }
            db.KbDocuments.Add(doc);
        }
    }
}
