using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Catalog;
using Rosetta.DAL.Entites.Core;
using Roshetta.BLL.DTOs;
using Roshetta.BLL.Services.Interfaces;

namespace Roshetta.BLL.Services.Implementations
{
    /// <summary>
    /// Clinical text (uses, side effects, warnings) is only visible to customers
    /// after a named reviewer approves it (Project Proposal, Module A).
    /// </summary>
    public class MedicineReviewService : IMedicineReviewService
    {
        private readonly RoshettaDbContext _context;
        private readonly ILogger<MedicineReviewService> _logger;

        public MedicineReviewService(RoshettaDbContext context, ILogger<MedicineReviewService> logger)
        {
            _context = context;
            _logger = logger;
        }

        private static string Normalize(string? s) => string.IsNullOrWhiteSpace(s) ? "Pending" : s;

        public async Task<List<MedicineReviewItemDto>> GetQueueAsync(string? status)
        {
            var query = _context.Medicines.AsNoTracking().Include(m => m.ReviewedByUser).AsQueryable();

            switch (status)
            {
                case "Approved": query = query.Where(m => m.ContentStatus == "Approved"); break;
                case "Rejected": query = query.Where(m => m.ContentStatus == "Rejected"); break;
                case "All": break;
                default:
                    query = query.Where(m => m.ContentStatus == null || m.ContentStatus == "" || m.ContentStatus == "Pending");
                    break;
            }

            var list = await query.OrderBy(m => m.NameEn).ToListAsync();
            return list.Select(m => new MedicineReviewItemDto
            {
                MedicineId = m.MedicineId,
                NameEn = m.NameEn,
                NameAr = m.NameAr,
                PrescriptionType = m.PrescriptionType,
                ContentStatus = Normalize(m.ContentStatus),
                ContentVersion = m.ContentVersion,
                ReviewedBy = m.ReviewedByUser?.FullName,
                ReviewedAt = m.ReviewedAt
            }).ToList();
        }

        public async Task<MedicineReviewDetailsDto?> GetDetailsAsync(int medicineId)
        {
            var m = await _context.Medicines.AsNoTracking()
                .Include(x => x.ReviewedByUser)
                .Include(x => x.MedicineIngredients).ThenInclude(mi => mi.Ingredient)
                .Include(x => x.Products)
                .FirstOrDefaultAsync(x => x.MedicineId == medicineId);
            if (m == null) return null;

            return new MedicineReviewDetailsDto
            {
                MedicineId = m.MedicineId,
                NameEn = m.NameEn,
                NameAr = m.NameAr,
                PrescriptionType = m.PrescriptionType,
                ContentStatus = Normalize(m.ContentStatus),
                ContentVersion = m.ContentVersion,
                ReviewedBy = m.ReviewedByUser?.FullName,
                ReviewedAt = m.ReviewedAt,
                IntendedUse = m.IntendedUse,
                SideEffects = m.SideEffects,
                Warnings = m.Warnings,
                Ingredients = m.MedicineIngredients
                    .Select(mi => string.IsNullOrWhiteSpace(mi.IngredientStrength)
                        ? mi.Ingredient.NameEn
                        : $"{mi.Ingredient.NameEn} ({mi.IngredientStrength})").ToList(),
                Products = m.Products
                    .Select(p => $"{p.BrandNameEn ?? m.NameEn} {p.Strength} {p.PackSize}".Trim()).ToList()
            };
        }

        public async Task<(bool Success, string Message)> ApproveAsync(int userId, int medicineId)
        {
            var m = await _context.Medicines.FirstOrDefaultAsync(x => x.MedicineId == medicineId);
            if (m == null) return (false, "Medicine not found.");
            if (m.ContentStatus == "Approved") return (false, "This content is already approved.");

            m.ContentStatus = "Approved";
            m.ReviewedByUserId = userId;
            m.ReviewedAt = DateTime.UtcNow;
            m.ContentVersion = NextVersion(m.ContentVersion);

            _context.AuditLogs.Add(new AuditLog
            {
                ActorUserId = userId,
                Action = $"MedicineContentApproved:v{m.ContentVersion}",
                EntityType = nameof(Medicine),
                EntityId = m.MedicineId
            });
            await _context.SaveChangesAsync();
            return (true, $"{m.NameEn} content approved (version {m.ContentVersion}).");
        }

        public async Task<(bool Success, string Message)> RejectAsync(int userId, int medicineId, string? reason)
        {
            var m = await _context.Medicines.FirstOrDefaultAsync(x => x.MedicineId == medicineId);
            if (m == null) return (false, "Medicine not found.");
            if (m.ContentStatus == "Rejected") return (false, "This content is already rejected.");

            m.ContentStatus = "Rejected";
            m.ReviewedByUserId = userId;
            m.ReviewedAt = DateTime.UtcNow;

            _context.AuditLogs.Add(new AuditLog
            {
                ActorUserId = userId,
                Action = "MedicineContentRejected",
                EntityType = nameof(Medicine),
                EntityId = m.MedicineId
            });
            await _context.SaveChangesAsync();

            // The Medicine table has no column for a rejection note, so it is logged instead.
            if (!string.IsNullOrWhiteSpace(reason))
                _logger.LogInformation("Medicine {MedicineId} rejected by user {UserId}: {Reason}", m.MedicineId, userId, reason);

            return (true, $"{m.NameEn} content rejected and sent back for correction.");
        }

        private static string NextVersion(string? current)
        {
            if (!string.IsNullOrWhiteSpace(current))
            {
                var parts = current.Trim().TrimStart('v', 'V').Split('.');
                if (parts.Length == 2 && int.TryParse(parts[0], out var major) && int.TryParse(parts[1], out var minor))
                    return $"{major}.{minor + 1}";
            }
            return "1.0";
        }
    }
}
