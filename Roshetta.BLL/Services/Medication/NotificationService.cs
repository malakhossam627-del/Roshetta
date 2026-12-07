using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.ViewModels.Medication;
using Rosetta.DAL.Data.Contexts;

namespace Roshetta.BLL.Services.Medication
{
    public interface INotificationService
    {
        Task<List<NotificationVm>> GetAllAsync(int userId);
        Task<bool> MarkAsReadAsync(int userId, int notificationId);
    }

    public class NotificationService : INotificationService
    {
        private readonly RoshettaDbContext _db;
        public NotificationService(RoshettaDbContext db) => _db = db;

        public async Task<List<NotificationVm>> GetAllAsync(int userId)
        {
            var zone = await MedicationTime.ZoneForUserAsync(_db, userId);
            var now = DateTime.UtcNow;

            var rows = await _db.Notifications.AsNoTracking()
                .Where(n => n.UserId == userId && (n.ScheduledAtUtc == null || n.ScheduledAtUtc <= now))
                .OrderByDescending(n => n.ScheduledAtUtc ?? n.SentAtUtc)
                .Take(100)
                .Select(n => new
                {
                    n.NotificationId, n.NotificationType, n.Status, n.ScheduledAtUtc, n.SentAtUtc, n.OrderId,
                    DoseName = n.DoseEvent != null
                        ? (n.DoseEvent.Schedule.PlanItem.MedicineNameEntered ?? n.DoseEvent.Schedule.PlanItem.Medicine.NameEn)
                        : null,
                    RefillName = n.RefillAlert != null
                        ? (n.RefillAlert.PlanItem.MedicineNameEntered ?? n.RefillAlert.PlanItem.Medicine.NameEn)
                        : null
                })
                .ToListAsync();

            return rows.Select(r =>
            {
                var (title, message) = r.NotificationType switch
                {
                    "DoseReminder" => ("Time for your medicine", r.DoseName ?? ""),
                    "RefillAlert" => ("Time to refill", $"{r.RefillName} is running low"),
                    _ => (r.NotificationType, r.OrderId.HasValue ? $"Order #{r.OrderId}" : "")
                };
                return new NotificationVm
                {
                    Id = r.NotificationId,
                    Title = title,
                    Message = message,
                    CreatedAt = MedicationTime.ToLocal(r.ScheduledAtUtc ?? r.SentAtUtc ?? now, zone),
                    IsRead = r.Status == "Read"
                };
            }).ToList();
        }

        public async Task<bool> MarkAsReadAsync(int userId, int notificationId)
        {
            var n = await _db.Notifications.FirstOrDefaultAsync(x => x.NotificationId == notificationId && x.UserId == userId);
            if (n == null) return false;
            n.Status = "Read";
            await _db.SaveChangesAsync();
            return true;
        }
    }
}
