using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Catalog;
using Rosetta.DAL.Entites.Order;
using Rosetta.DAL.Entites.Pharmacy;

namespace Roshetta.BLL.Services.DataSeeder
{
    /// <summary>
    /// Extra synthetic data for the Pharmacy Dashboard module (Nourhan Gamal).
    /// Runs after DemoDataSeeder and is idempotent. Synthetic data only.
    /// </summary>
    public static class PharmacyModuleSeeder
    {
        public static async Task SeedAsync(RoshettaDbContext context)
        {
            var pharmacy = await context.Pharmacies.OrderBy(p => p.PharmacyId).FirstOrDefaultAsync();
            var customer = await context.AppUsers.OrderBy(u => u.UserId).FirstOrDefaultAsync();
            if (pharmacy == null || customer == null) return;

            // 1) Medicines whose clinical text still needs a pharmacist's review
            if (!await context.Medicines.AnyAsync(m => m.ContentStatus == "Pending"))
            {
                context.Medicines.AddRange(
                    new Medicine
                    {
                        NameEn = "Omeprazole 20mg",
                        NameAr = "أوميبرازول ٢٠ مجم",
                        IntendedUse = "Reduces stomach acid for heartburn and stomach ulcers",
                        SideEffects = "Headache, nausea, diarrhea",
                        Warnings = "Long-term use should be supervised by a doctor.",
                        PrescriptionType = "OTC",
                        ContentStatus = "Pending"
                    },
                    new Medicine
                    {
                        NameEn = "Ventolin Inhaler 100mcg",
                        NameAr = "فنتولين بخاخ ١٠٠ ميكروجرام",
                        IntendedUse = "Relief of asthma symptoms (Salbutamol)",
                        SideEffects = "Tremor, fast heartbeat, headache",
                        Warnings = "Prescription only. Seek urgent help if relief does not last.",
                        PrescriptionType = "Rx",
                        ContentStatus = "Pending"
                    },
                    new Medicine
                    {
                        NameEn = "Cetirizine 10mg",
                        NameAr = "سيتريزين ١٠ مجم",
                        IntendedUse = "Relief of allergy symptoms",
                        SideEffects = "Drowsiness, dry mouth",
                        Warnings = "May cause drowsiness. Use caution when driving.",
                        PrescriptionType = "OTC",
                        ContentStatus = "Pending"
                    });
                await context.SaveChangesAsync();
            }

            // 2) Approved products with low / zero stock so the inventory alerts have something to show
            if (!await context.Products.AnyAsync(p => p.SKU == "BRF-400-30"))
            {
                var brufen = new Medicine
                {
                    NameEn = "Brufen 400mg",
                    NameAr = "بروفين ٤٠٠ مجم",
                    IntendedUse = "Pain, inflammation and fever (Ibuprofen)",
                    SideEffects = "Stomach upset, heartburn",
                    Warnings = "Take with food. Avoid if you have stomach ulcers.",
                    PrescriptionType = "OTC",
                    ContentStatus = "Approved",
                    ContentVersion = "1.0"
                };
                var cataflam = new Medicine
                {
                    NameEn = "Cataflam 50mg",
                    NameAr = "كاتافلام ٥٠ مجم",
                    IntendedUse = "Pain and inflammation (Diclofenac potassium)",
                    SideEffects = "Stomach pain, dizziness",
                    Warnings = "Not for people with heart or kidney disease without medical advice.",
                    PrescriptionType = "OTC",
                    ContentStatus = "Approved",
                    ContentVersion = "1.0"
                };
                context.Medicines.AddRange(brufen, cataflam);
                await context.SaveChangesAsync();

                var pBrufen = new Product
                {
                    MedicineId = brufen.MedicineId, BrandNameEn = "Brufen 400", BrandNameAr = "بروفين ٤٠٠",
                    Strength = "400mg", DosageForm = "Film-coated Tablets", PackSize = "30 Tablets",
                    SKU = "BRF-400-30", IsActive = true
                };
                var pCataflam = new Product
                {
                    MedicineId = cataflam.MedicineId, BrandNameEn = "Cataflam 50", BrandNameAr = "كاتافلام ٥٠",
                    Strength = "50mg", DosageForm = "Coated Tablets", PackSize = "20 Tablets",
                    SKU = "CTF-50-20", IsActive = true
                };
                context.Products.AddRange(pBrufen, pCataflam);
                await context.SaveChangesAsync();

                context.Inventories.AddRange(
                    new Inventory { PharmacyId = pharmacy.PharmacyId, ProductId = pBrufen.ProductId, StockQuantity = 8, UnitPrice = 58.00m },
                    new Inventory { PharmacyId = pharmacy.PharmacyId, ProductId = pCataflam.ProductId, StockQuantity = 0, UnitPrice = 36.50m });
                await context.SaveChangesAsync();
            }

            // 3) Orders for the pharmacist queue (one Rx waiting review, one new, one packed)
            if (!await context.CustomerOrders.AnyAsync(o => o.OrderNumber == "RSH-20261203-3001"))
            {
                var invs = await context.Inventories.Include(i => i.Product).ToListAsync();
                Inventory? Find(string sku) => invs.FirstOrDefault(i => i.Product.SKU == sku);

                var concor = Find("CNC-5MG-30");
                var panadol = Find("PAN-ADV-500");
                var cRetard = Find("CRT-500-10");
                if (concor == null || panadol == null || cRetard == null) return;

                async Task AddOrder(string number, string status, string? rx, int hoursAgo, Inventory inv, int qty, string note)
                {
                    var total = inv.UnitPrice * qty;
                    var order = new CustomerOrder
                    {
                        OrderNumber = number,
                        CustomerUserId = customer.UserId,
                        PharmacyId = pharmacy.PharmacyId,
                        Status = status,
                        RxReviewStatus = rx,
                        TotalAmount = total,
                        CreatedAt = DateTime.UtcNow.AddHours(-hoursAgo)
                    };
                    context.CustomerOrders.Add(order);
                    await context.SaveChangesAsync();

                    context.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.OrderId,
                        InventoryId = inv.InventoryId,
                        Quantity = qty,
                        UnitPriceSnapshot = inv.UnitPrice,
                        ProductNameSnapshot = inv.Product.BrandNameEn,
                        LineTotal = total
                    });
                    context.Payments.Add(new Payment
                    {
                        OrderId = order.OrderId,
                        Method = "Cash on Delivery",
                        Amount = total,
                        Status = "Pending"
                    });
                    context.OrderStatusHistories.Add(new OrderStatusHistory
                    {
                        OrderId = order.OrderId,
                        ChangedByUserId = customer.UserId,
                        Status = status,
                        Notes = note,
                        ChangedAt = order.CreatedAt
                    });
                    await context.SaveChangesAsync();
                }

                await AddOrder("RSH-20261203-3001", "Pharmacist Review", "PendingReview", 2, concor, 2,
                    "Order placed with prescription medicines. Awaiting pharmacist prescription verification.");
                await AddOrder("RSH-20261203-3002", "Placed", null, 1, panadol, 1,
                    "Order placed with Cash on Delivery.");
                await AddOrder("RSH-20261203-3003", "Packed", null, 5, cRetard, 2,
                    "Order packed and ready for courier.");
            }
        }
    }
}
