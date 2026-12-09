using Microsoft.EntityFrameworkCore;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Plan;

namespace Roshetta.BLL.Services.DataSeeder
{
    /// <summary>
    /// Two demo medication plans for the seeded customer, plus the doses of the last few days, so the
    /// dashboard, My Medications and the dose history show real data on a fresh in-memory database.
    /// Idempotent: it only runs for a customer who has no plans yet.
    /// </summary>
    public static class MedicationDemoSeeder
    {
        private const string AdminEmail = "admin@roshetta.local";
        private const string PharmacistEmail = "pharmacist@roshetta.local";

        public static async Task SeedAsync(RoshettaDbContext context)
        {
            var customer = await context.AppUsers
                .Where(u => u.Email != AdminEmail && u.Email != PharmacistEmail)
                .OrderBy(u => u.UserId)
                .FirstOrDefaultAsync();
            if (customer == null) return;

            if (await context.MedicationPlans.AnyAsync(p => p.UserId == customer.UserId)) return;

            var panadol = await context.Medicines.FirstOrDefaultAsync(m => m.NameEn == "Panadol Advance 500mg");
            var omega = await context.Medicines.FirstOrDefaultAsync(m => m.NameEn == "Limitless Omega 3");
            if (panadol == null || omega == null) return;

            var zone = Zone(customer.TimeZone);
            var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date;
            var started = today.AddDays(-5);

            var morning = new TimeSpan(8, 0, 0);
            var evening = new TimeSpan(20, 0, 0);

            var pain = NewPlan(customer.UserId, panadol.MedicineId, panadol.NameEn, "tablet", morning,
                "After food", 20, 5, started, customer.TimeZone);
            var supplement = NewPlan(customer.UserId, omega.MedicineId, omega.NameEn, "capsule", evening,
                "With dinner", 30, 7, started, customer.TimeZone);
            context.MedicationPlans.AddRange(pain, supplement);
            await context.SaveChangesAsync();

            // The last five days of doses, so the history and the adherence figure are not empty.
            // One evening dose was skipped, which is what a real week looks like.
            var schedules = new[] { (Schedule: pain.PlanItems.First().Schedules.First(), Time: morning),
                                    (Schedule: supplement.PlanItems.First().Schedules.First(), Time: evening) };
            for (var back = 5; back >= 1; back--)
            {
                var day = today.AddDays(-back);
                foreach (var (schedule, time) in schedules)
                {
                    var scheduledUtc = TimeZoneInfo.ConvertTimeToUtc(
                        DateTime.SpecifyKind(day + time, DateTimeKind.Unspecified), zone);
                    var skipped = back == 3 && time == evening;
                    context.DoseEvents.Add(new DoseEvent
                    {
                        ScheduleId = schedule.ScheduleId,
                        ScheduledAtUtc = scheduledUtc,
                        Status = skipped ? "Skipped" : "Taken",
                        ActionedAtUtc = scheduledUtc.AddMinutes(skipped ? 0 : 12)
                    });
                }
            }
            await context.SaveChangesAsync();
        }

        private static MedicationPlan NewPlan(int userId, int medicineId, string medicineName, string unit,
            TimeSpan time, string instructions, decimal supply, decimal refillThreshold, DateTime start,
            string? timeZone)
        {
            var item = new PlanItem
            {
                MedicineId = medicineId,
                MedicineNameEntered = medicineName,
                DoseAmount = 1m,
                DoseUnit = unit,
                Instructions = instructions,
                SupplyRemaining = supply,
                RefillThreshold = refillThreshold,
                IsActive = true
            };
            var schedule = new MedicationSchedule
            {
                ScheduleType = "Daily",
                StartDate = start,
                IsActive = true
            };
            schedule.ScheduleTimes.Add(new ScheduleTime { LocalTime = time });
            item.Schedules.Add(schedule);

            var plan = new MedicationPlan
            {
                UserId = userId,
                PlanName = medicineName,
                StartDate = start,
                Status = "Active",
                TimeZone = timeZone
            };
            plan.PlanItems.Add(item);
            return plan;
        }

        private static TimeZoneInfo Zone(string? id)
        {
            if (!string.IsNullOrWhiteSpace(id))
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { }
            }
            return TimeZoneInfo.Local;
        }
    }
}
