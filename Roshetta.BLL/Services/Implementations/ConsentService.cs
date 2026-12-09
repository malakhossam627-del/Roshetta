using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.DTOs;
using Roshetta.BLL.Services.Interfaces;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Consent;

namespace Roshetta.BLL.Services.Implementations
{
    public class ConsentService : IConsentService
    {
        private const string CurrentPolicyVersion = "1.0";

        private static readonly (string Purpose, string Title, string Description)[] Definitions =
        {
            ("DataProcessing",
             "Personal Data Processing",
             "Allow Roshetta to process your personal and health information to provide the service."),
            ("MedicationReminders",
             "Medication Reminders",
             "Send you reminders and alerts about your medication schedule."),
            ("HealthDataSharing",
             "Share Data with Pharmacists",
             "Let licensed pharmacists view your medication plans to review your orders."),
            ("MarketingEmails",
             "Health Tips & Offers",
             "Receive health tips, news and promotional offers by email.")
        };

        private readonly RoshettaDbContext _db;

        public ConsentService(RoshettaDbContext db) { _db = db; }

        public async Task<List<ConsentItemDto>> GetAllAsync(int userId)
        {
            var records = await _db.Set<ConsentRecord>()
                .Where(c => c.UserId == userId)
                .ToListAsync();

            // latest record per purpose
            var latest = records
                .GroupBy(r => r.Purpose)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.ConsentId).First());

            return Definitions.Select(d =>
            {
                latest.TryGetValue(d.Purpose, out var r);
                return new ConsentItemDto
                {
                    Purpose = d.Purpose,
                    Title = d.Title,
                    Description = d.Description,
                    IsGranted = r?.IsGranted ?? false,
                    PolicyVersion = r?.PolicyVersion,
                    GrantedAt = r?.GrantedAt,
                    WithdrawnAt = r?.WithdrawnAt
                };
            }).ToList();
        }

        public async Task<bool> GrantAsync(int userId, string purpose)
        {
            if (!IsKnown(purpose)) return false;

            var record = await FindLatestAsync(userId, purpose);
            if (record == null)
            {
                record = new ConsentRecord { UserId = userId, Purpose = purpose };
                _db.Set<ConsentRecord>().Add(record);
            }

            record.IsGranted = true;
            record.PolicyVersion = CurrentPolicyVersion;
            record.GrantedAt = DateTime.UtcNow;
            record.WithdrawnAt = null;

            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> WithdrawAsync(int userId, string purpose)
        {
            if (!IsKnown(purpose)) return false;

            var record = await FindLatestAsync(userId, purpose);
            if (record == null || !record.IsGranted) return false;

            record.IsGranted = false;
            record.WithdrawnAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return true;
        }

        private static bool IsKnown(string purpose) =>
            Definitions.Any(d => d.Purpose == purpose);

        private Task<ConsentRecord?> FindLatestAsync(int userId, string purpose) =>
            _db.Set<ConsentRecord>()
                .Where(c => c.UserId == userId && c.Purpose == purpose)
                .OrderByDescending(c => c.ConsentId)
                .FirstOrDefaultAsync();
    }
}