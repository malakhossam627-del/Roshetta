using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.ViewModels.Medication;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Plan;
using NotificationEntity = Rosetta.DAL.Entites.Notification.Notification;

namespace Roshetta.BLL.Services.Medication
{
    public interface IDoseEventService
    {
        Task<TodayVm> GetDayAsync(int userId, DateTime? date);
        Task<List<DoseEventVm>> GetHistoryAsync(int userId);
        Task<bool> MarkTakenAsync(int userId, int doseEventId);
        Task<bool> SkipAsync(int userId, int doseEventId);
        Task<bool> SnoozeAsync(int userId, int doseEventId, int minutes = 10);
    }

    public class DoseEventService : IDoseEventService
    {
        private readonly RoshettaDbContext _db;
        public DoseEventService(RoshettaDbContext db) => _db = db;

        public async Task<TodayVm> GetDayAsync(int userId, DateTime? date)
        {
            var zone = await MedicationTime.ZoneForUserAsync(_db, userId);
            var day = (date ?? MedicationTime.ToLocal(DateTime.UtcNow, zone)).Date;

            await ReleaseDueSnoozesAsync(userId);
            await GenerateAsync(userId, day, zone);

            var startUtc = MedicationTime.ToUtc(day, zone);
            var endUtc = MedicationTime.ToUtc(day.AddDays(1), zone);
            var rows = await QueryEvents(userId)
                .Where(e => e.ScheduledAtUtc >= startUtc && e.ScheduledAtUtc < endUtc)
                .OrderBy(e => e.ScheduledAtUtc)
                .ToListAsync();

            return new TodayVm { Date = day, Events = rows.Select(r => ToVm(r, zone)).ToList() };
        }

        public async Task<List<DoseEventVm>> GetHistoryAsync(int userId)
        {
            var zone = await MedicationTime.ZoneForUserAsync(_db, userId);
            var now = DateTime.UtcNow;
            var rows = await QueryEvents(userId)
                .Where(e => e.ActionedAtUtc != null || e.ScheduledAtUtc < now)
                .OrderByDescending(e => e.ScheduledAtUtc)
                .Take(200)
                .ToListAsync();
            return rows.Select(r => ToVm(r, zone)).ToList();
        }

        public async Task<bool> MarkTakenAsync(int userId, int doseEventId)
        {
            var e = await FindOwnedAsync(userId, doseEventId);
            if (e == null || e.Status == "Taken") return false;

            e.Status = "Taken";
            e.ActionedAtUtc = DateTime.UtcNow;
            e.SnoozedUntilUtc = null;

            var item = e.Schedule.PlanItem;
            if (item.SupplyRemaining.HasValue)
            {
                var dose = item.DoseAmount is > 0m ? item.DoseAmount.Value : 1m;
                item.SupplyRemaining = Math.Max(0m, item.SupplyRemaining.Value - dose);
                if (item.RefillThreshold.HasValue && item.SupplyRemaining <= item.RefillThreshold)
                    await RaiseRefillAlertAsync(item, userId);
            }
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SkipAsync(int userId, int doseEventId)
        {
            var e = await FindOwnedAsync(userId, doseEventId);
            if (e == null || (e.Status != "Pending" && e.Status != "Snoozed")) return false;
            e.Status = "Skipped";
            e.ActionedAtUtc = DateTime.UtcNow;
            e.SnoozedUntilUtc = null;
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SnoozeAsync(int userId, int doseEventId, int minutes = 10)
        {
            var e = await FindOwnedAsync(userId, doseEventId);
            if (e == null || (e.Status != "Pending" && e.Status != "Snoozed")) return false;
            e.Status = "Snoozed";
            e.SnoozedUntilUtc = DateTime.UtcNow.AddMinutes(minutes);
            await _db.SaveChangesAsync();
            return true;
        }

        // ---- helpers ----

        private sealed class EventRow
        {
            public int DoseEventId { get; set; }
            public DateTime ScheduledAtUtc { get; set; }
            public string Status { get; set; } = "";
            public DateTime? ActionedAtUtc { get; set; }
            public string? Name { get; set; }
            public decimal? DoseAmount { get; set; }
            public string? DoseUnit { get; set; }
        }

        private IQueryable<EventRow> QueryEvents(int userId) =>
            _db.DoseEvents.AsNoTracking()
                .Where(e => e.Schedule.IsActive && e.Schedule.PlanItem.Plan.UserId == userId)
                .Select(e => new EventRow
                {
                    DoseEventId = e.DoseEventId,
                    ScheduledAtUtc = e.ScheduledAtUtc,
                    Status = e.Status,
                    ActionedAtUtc = e.ActionedAtUtc,
                    Name = e.Schedule.PlanItem.MedicineNameEntered ?? e.Schedule.PlanItem.Medicine.NameEn,
                    DoseAmount = e.Schedule.PlanItem.DoseAmount,
                    DoseUnit = e.Schedule.PlanItem.DoseUnit
                });

        private static DoseEventVm ToVm(EventRow r, TimeZoneInfo zone) => new()
        {
            Id = r.DoseEventId,
            MedicineName = r.Name ?? "",
            DoseText = MedicationTime.FormatDose(r.DoseAmount, r.DoseUnit),
            ScheduledAt = MedicationTime.ToLocal(r.ScheduledAtUtc, zone),
            Status = r.Status
        };

        private Task<DoseEvent?> FindOwnedAsync(int userId, int id) =>
            _db.DoseEvents
                .Include(x => x.Schedule).ThenInclude(s => s.PlanItem).ThenInclude(i => i.Plan)
                .FirstOrDefaultAsync(x => x.DoseEventId == id && x.Schedule.PlanItem.Plan.UserId == userId);

        // A snoozed dose is due again once its snooze time has passed, so it comes back as something to take.
        private async Task ReleaseDueSnoozesAsync(int userId)
        {
            var now = DateTime.UtcNow;
            var due = await _db.DoseEvents
                .Where(e => e.Status == "Snoozed" && e.SnoozedUntilUtc != null && e.SnoozedUntilUtc.Value <= now
                    && e.Schedule.PlanItem.Plan.UserId == userId)
                .ToListAsync();
            if (due.Count == 0) return;

            foreach (var e in due)
            {
                e.Status = "Pending";
                e.SnoozedUntilUtc = null;
            }
            await _db.SaveChangesAsync();
        }

        // Creates the dose events of one day from the active schedules (safe to call many times).
        private async Task GenerateAsync(int userId, DateTime day, TimeZoneInfo zone)
        {
            var startUtc = MedicationTime.ToUtc(day, zone);
            var endUtc = MedicationTime.ToUtc(day.AddDays(1), zone);

            var schedules = await _db.MedicationSchedules
                .Include(s => s.ScheduleTimes).Include(s => s.Weekdays)
                .Where(s => s.IsActive && s.ScheduleType != "Interval"
                    && s.PlanItem.IsActive && s.PlanItem.Plan.UserId == userId && s.PlanItem.Plan.Status == "Active"
                    && s.StartDate <= day && (s.EndDate == null || s.EndDate >= day))
                .ToListAsync();
            if (schedules.Count == 0) return;

            var ids = schedules.Select(s => s.ScheduleId).ToList();
            var existing = await _db.DoseEvents
                .Where(e => ids.Contains(e.ScheduleId) && e.ScheduledAtUtc >= startUtc && e.ScheduledAtUtc < endUtc)
                .Select(e => new { e.ScheduleId, e.ScheduledAtUtc })
                .ToListAsync();
            var seen = new HashSet<(int, DateTime)>(existing.Select(e => (e.ScheduleId, e.ScheduledAtUtc)));

            var isToday = day == MedicationTime.ToLocal(DateTime.UtcNow, zone).Date;
            var changed = false;

            foreach (var s in schedules)
            {
                if (s.Weekdays.Count > 0 && s.Weekdays.All(w => w.DayOfWeek != (int)day.DayOfWeek)) continue;
                foreach (var t in s.ScheduleTimes)
                {
                    var utc = MedicationTime.ToUtc(day + t.LocalTime, zone);
                    if (!seen.Add((s.ScheduleId, utc))) continue;

                    var ev = new DoseEvent { ScheduleId = s.ScheduleId, ScheduledAtUtc = utc, Status = "Pending" };
                    if (isToday)
                    {
                        ev.Notifications.Add(new NotificationEntity
                        {
                            UserId = userId,
                            NotificationType = "DoseReminder",
                            Channel = "InApp",
                            Status = "Pending",
                            ScheduledAtUtc = utc
                        });
                    }
                    _db.DoseEvents.Add(ev);
                    changed = true;
                }
            }
            if (changed) await _db.SaveChangesAsync();
        }

        private async Task RaiseRefillAlertAsync(PlanItem item, int userId)
        {
            var already = await _db.RefillAlerts.AnyAsync(a => a.PlanItemId == item.PlanItemId && a.Status == "Pending");
            if (already) return;

            var alert = new RefillAlert
            {
                PlanItemId = item.PlanItemId,
                TriggeredAt = DateTime.UtcNow,
                ThresholdAtTrigger = item.RefillThreshold,
                Status = "Pending"
            };
            alert.Notifications.Add(new NotificationEntity
            {
                UserId = userId,
                NotificationType = "RefillAlert",
                Channel = "InApp",
                Status = "Pending",
                SentAtUtc = DateTime.UtcNow
            });
            _db.RefillAlerts.Add(alert);
        }
    }
}
