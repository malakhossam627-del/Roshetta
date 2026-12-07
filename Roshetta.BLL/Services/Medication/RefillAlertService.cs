using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.ViewModels.Medication;
using Rosetta.DAL.Data.Contexts;

namespace Roshetta.BLL.Services.Medication
{
    public interface IRefillAlertService
    {
        Task<List<RefillAlertVm>> GetPendingAsync(int userId);
        Task<bool> DismissAsync(int userId, int alertId);
    }

    public class RefillAlertService : IRefillAlertService
    {
        private readonly RoshettaDbContext _db;
        public RefillAlertService(RoshettaDbContext db) => _db = db;

        public async Task<List<RefillAlertVm>> GetPendingAsync(int userId)
        {
            var rows = await _db.RefillAlerts.AsNoTracking()
                .Where(a => a.Status == "Pending" && a.PlanItem.Plan.UserId == userId)
                .OrderByDescending(a => a.TriggeredAt)
                .Select(a => new
                {
                    a.RefillAlertId,
                    Name = a.PlanItem.MedicineNameEntered ?? a.PlanItem.Medicine.NameEn,
                    a.PlanItem.SupplyRemaining,
                    a.PlanItem.DoseAmount,
                    PerDay = a.PlanItem.Schedules.Where(s => s.IsActive).SelectMany(s => s.ScheduleTimes).Count()
                })
                .ToListAsync();

            return rows.Select(r =>
            {
                var dose = r.DoseAmount is > 0m ? r.DoseAmount.Value : 1m;
                var perDay = Math.Max(1, r.PerDay);
                var daysLeft = (int)Math.Floor((r.SupplyRemaining ?? 0m) / (dose * perDay));
                return new RefillAlertVm { Id = r.RefillAlertId, MedicineName = r.Name ?? "", DaysLeft = daysLeft };
            }).ToList();
        }

        public async Task<bool> DismissAsync(int userId, int alertId)
        {
            var a = await _db.RefillAlerts
                .FirstOrDefaultAsync(x => x.RefillAlertId == alertId && x.PlanItem.Plan.UserId == userId);
            if (a == null) return false;
            a.Status = "Dismissed";
            await _db.SaveChangesAsync();
            return true;
        }
    }
}
