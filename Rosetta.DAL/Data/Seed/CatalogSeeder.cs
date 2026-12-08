using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Catalog;
using Rosetta.DAL.Entites.Pharmacy;

namespace Rosetta.DAL.Data.Seed
{
    public static class CatalogSeeder
    {
        public static void Seed(RoshettaDbContext db)
        {
            // Run only if there are no medicines yet (safe for teammates' seeds)
            if (db.Set<Medicine>().Any()) return;

            // Reuse the first pharmacy if one exists, otherwise create one
            var pharmacy = db.Set<PharmacyModel>().FirstOrDefault();
            if (pharmacy == null)
            {
                pharmacy = new PharmacyModel
                {
                    Name = "Roshetta Demo Pharmacy",
                    LicenseNumber = "DEMO-0001",
                    Phone = "0100000000",
                    AddressText = "Cairo, Egypt"
                };
                db.Set<PharmacyModel>().Add(pharmacy);
            }

            // stock: null = no inventory row, 0 = out of stock
            var items = new[]
            {
                (En: "Paracetamol", Ar: "باراسيتامول", Use: "Relief of mild to moderate pain and fever.",
                 Side: "Rare: skin rash, nausea.", Warn: "Do not exceed 4 g per day. Avoid with liver disease.",
                 Type: "OTC", Brand: "Panadol", BrandAr: "بانادول", Str: "500 mg", Form: "Tablet", Pack: "24 tablets",
                 Sku: "PAN-500-24", Price: 45m, Stock: (int?)120),

                (En: "Ibuprofen", Ar: "ايبوبروفين", Use: "Relief of pain, inflammation and fever.",
                 Side: "Stomach upset, heartburn, dizziness.", Warn: "Take with food. Avoid in stomach ulcers.",
                 Type: "OTC", Brand: "Brufen", BrandAr: "بروفين", Str: "400 mg", Form: "Tablet", Pack: "30 tablets",
                 Sku: "BRU-400-30", Price: 62m, Stock: (int?)80),

                (En: "Amoxicillin + Clavulanate", Ar: "اموكسيسيلين + كلافيولانيك", Use: "Treatment of bacterial infections.",
                 Side: "Diarrhea, nausea, skin rash.", Warn: "Prescription only. Tell your doctor if allergic to penicillin.",
                 Type: "Rx", Brand: "Augmentin", BrandAr: "اوجمنتين", Str: "1 g", Form: "Tablet", Pack: "14 tablets",
                 Sku: "AUG-1G-14", Price: 135m, Stock: (int?)40),

                (En: "Vitamin C", Ar: "فيتامين سي", Use: "Vitamin C supplement and immune support.",
                 Side: "High doses may cause stomach upset.", Warn: "Keep out of reach of children.",
                 Type: "OTC", Brand: "Cevarol", BrandAr: "سيفارول", Str: "500 mg", Form: "Effervescent", Pack: "20 tablets",
                 Sku: "CEV-500-20", Price: 55m, Stock: (int?)200),

                (En: "Bisoprolol", Ar: "بيسوبرولول", Use: "Treatment of high blood pressure and heart failure.",
                 Side: "Tiredness, cold hands, slow heartbeat.", Warn: "Prescription only. Do not stop suddenly.",
                 Type: "Rx", Brand: "Concor", BrandAr: "كونكور", Str: "5 mg", Form: "Tablet", Pack: "30 tablets",
                 Sku: "CON-5-30", Price: 98m, Stock: (int?)35),

                (En: "Diclofenac", Ar: "ديكلوفيناك", Use: "Relief of pain and inflammation (joints, muscles).",
                 Side: "Stomach pain, dizziness.", Warn: "Avoid in heart disease and stomach ulcers.",
                 Type: "OTC", Brand: "Cataflam", BrandAr: "كاتافلام", Str: "50 mg", Form: "Tablet", Pack: "20 tablets",
                 Sku: "CAT-50-20", Price: 70m, Stock: (int?)0),   // OUT OF STOCK

                (En: "Cetirizine", Ar: "سيتريزين", Use: "Relief of allergy symptoms.",
                 Side: "Drowsiness, dry mouth.", Warn: "May cause drowsiness. Be careful when driving.",
                 Type: "OTC", Brand: "Zyrtec", BrandAr: "زيرتك", Str: "10 mg", Form: "Tablet", Pack: "10 tablets",
                 Sku: "ZYR-10-10", Price: 48m, Stock: (int?)90),

                (En: "Vitamin D3", Ar: "فيتامين د3", Use: "Treatment and prevention of vitamin D deficiency.",
                 Side: "Rare at normal doses.", Warn: "Do not combine with other vitamin D products without advice.",
                 Type: "OTC", Brand: "Devarol", BrandAr: "ديفارول", Str: "200000 IU", Form: "Ampoule", Pack: "1 ampoule",
                 Sku: "DEV-200K-1", Price: 0m, Stock: (int?)null) // NO INVENTORY
            };

            foreach (var i in items)
            {
                var medicine = new Medicine
                {
                    NameEn = i.En,
                    NameAr = i.Ar,
                    IntendedUse = i.Use,
                    SideEffects = i.Side,
                    Warnings = i.Warn,
                    PrescriptionType = i.Type,
                    ContentStatus = "Approved",
                    ContentVersion = "1.0"
                };

                var product = new Product
                {
                    BrandNameEn = i.Brand,
                    BrandNameAr = i.BrandAr,
                    Strength = i.Str,
                    DosageForm = i.Form,
                    PackSize = i.Pack,
                    SKU = i.Sku,
                    IsActive = true
                };

                if (i.Stock.HasValue)
                {
                    product.Inventories.Add(new Inventory
                    {
                        Pharmacy = pharmacy,
                        StockQuantity = i.Stock.Value,
                        UnitPrice = i.Price,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                medicine.Products.Add(product);
                db.Set<Medicine>().Add(medicine);
            }

            db.SaveChanges();
        }
    }
}