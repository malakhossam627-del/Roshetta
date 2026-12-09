using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.ViewModels.Medication;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Plan;

namespace Roshetta.BLL.Services.Medication
{
    public interface IMedicationScheduleService
    {
        Task<ScheduleFormVm?> NewAsync(int userId, int planId);
        Task<ScheduleFormVm?> GetAsync(int userId, int scheduleId);
        Task<ServiceResult> CreateAsync(int userId, ScheduleFormVm vm);
        Task<ServiceResult> UpdateAsync(int userId, ScheduleFormVm vm);
        Task<int?> DeleteAsync(int userId, int scheduleId);
    }

    public class MedicationScheduleService : IMedicationScheduleService
    {
        private readonly RoshettaDbContext _db;
        public MedicationScheduleService(RoshettaDbContext db) => _db = db;

        private async Task<(MedicationPlan? Plan, PlanItem? Item)> FindPlanAsync(int userId, int planId)
        {
            var plan = await _db.MedicationPlans.Include(p => p.PlanItems)
                .FirstOrDefaultAsync(p => p.PlanId == planId && p.UserId == userId && p.Status == "Active");
            var item = plan?.PlanItems.Where(i => i.IsActive).OrderBy(i => i.PlanItemId).FirstOrDefault();
            return (plan, item);
        }

        public async Task<ScheduleFormVm?> NewAsync(int userId, int planId)
        {
            var (plan, item) = await FindPlanAsync(userId, planId);
            return plan == null || item == null ? null : new ScheduleFormVm { PlanId = planId };
        }

        public async Task<ScheduleFormVm?> GetAsync(int userId, int scheduleId)
        {
            var s = await _db.MedicationSchedules.AsNoTracking()
                .Include(x => x.ScheduleTimes).Include(x => x.Weekdays).Include(x => x.PlanItem)
                .FirstOrDefaultAsync(x => x.ScheduleId == scheduleId && x.IsActive && x.PlanItem.Plan.UserId == userId);
            if (s == null) return null;
            return new ScheduleFormVm
            {
                Id = s.ScheduleId,
                PlanId = s.PlanItem.PlanId,
                TimeOfDay = s.ScheduleTimes.Select(t => t.LocalTime).DefaultIfEmpty(new TimeSpan(8, 0, 0)).Min(),
                Days = DaysMap.ToLabel(s.Weekdays.Select(w => w.DayOfWeek))
            };
        }

        public async Task<ServiceResult> CreateAsync(int userId, ScheduleFormVm vm)
        {
            var (plan, item) = await FindPlanAsync(userId, vm.PlanId);
            if (plan == null || item == null) return ServiceResult.Fail("Plan not found.");

            var clash = await _db.MedicationSchedules
                .AnyAsync(s => s.IsActive && s.PlanItemId == item.PlanItemId
                    && s.ScheduleTimes.Any(t => t.LocalTime == vm.TimeOfDay));
            if (clash) return ServiceResult.Fail("This plan already has a dose at that time.");

            var days = DaysMap.ToWeekdays(vm.Days);
            var schedule = new MedicationSchedule
            {
                PlanItemId = item.PlanItemId,
                ScheduleType = days.Count == 0 ? "Daily" : "Weekly",
                StartDate = plan.StartDate,
                EndDate = plan.EndDate,
                IsActive = true
            };
            schedule.ScheduleTimes.Add(new ScheduleTime { LocalTime = vm.TimeOfDay });
            foreach (var d in days) schedule.Weekdays.Add(new ScheduleWeekday { DayOfWeek = d });
            _db.MedicationSchedules.Add(schedule);
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> UpdateAsync(int userId, ScheduleFormVm vm)
        {
            var s = await _db.MedicationSchedules
                .Include(x => x.ScheduleTimes).Include(x => x.Weekdays).Include(x => x.PlanItem)
                .FirstOrDefaultAsync(x => x.ScheduleId == vm.Id && x.IsActive && x.PlanItem.Plan.UserId == userId);
            if (s == null) return ServiceResult.Fail("Dose time not found.");

            var clash = await _db.MedicationSchedules
                .AnyAsync(x => x.IsActive && x.ScheduleId != s.ScheduleId && x.PlanItemId == s.PlanItemId
                    && x.ScheduleTimes.Any(t => t.LocalTime == vm.TimeOfDay));
            if (clash) return ServiceResult.Fail("Another dose time on this plan already uses that time.");

            var wanted = DaysMap.ToWeekdays(vm.Days);
            s.ScheduleType = wanted.Count == 0 ? "Daily" : "Weekly";

            var time = s.ScheduleTimes.OrderBy(t => t.ScheduleTimeId).FirstOrDefault();
            if (time == null) s.ScheduleTimes.Add(new ScheduleTime { LocalTime = vm.TimeOfDay });
            else time.LocalTime = vm.TimeOfDay;

            foreach (var w in s.Weekdays.Where(w => !wanted.Contains(w.DayOfWeek)).ToList()) _db.ScheduleWeekdays.Remove(w);
            foreach (var d in wanted.Where(d => s.Weekdays.All(w => w.DayOfWeek != d))) s.Weekdays.Add(new ScheduleWeekday { DayOfWeek = d });

            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        // Soft delete: dose events already generated keep pointing at this schedule.
        public async Task<int?> DeleteAsync(int userId, int scheduleId)
        {
            var s = await _db.MedicationSchedules.Include(x => x.PlanItem)
                .FirstOrDefaultAsync(x => x.ScheduleId == scheduleId && x.PlanItem.Plan.UserId == userId);
            if (s == null) return null;
            s.IsActive = false;
            await _db.SaveChangesAsync();
            return s.PlanItem.PlanId;
        }
    }
}
