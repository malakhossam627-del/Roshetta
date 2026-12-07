using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.ViewModels.Medication;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Catalog;
using Rosetta.DAL.Entites.Plan;

namespace Roshetta.BLL.Services.Medication
{
    public interface IMedicationPlanService
    {
        Task<List<PlanListItemVm>> GetAllAsync(int userId);
        Task<PlanDetailsVm?> GetDetailsAsync(int userId, int planId);
        Task<PlanFormVm> NewFormAsync();
        Task<PlanFormVm?> GetForEditAsync(int userId, int planId);
        Task<List<string>> GetMedicineOptionsAsync();
        Task<ServiceResult> CreateAsync(int userId, PlanFormVm vm);
        Task<ServiceResult> UpdateAsync(int userId, PlanFormVm vm);
        Task<bool> DeactivateAsync(int userId, int planId);
    }

    public class MedicationPlanService : IMedicationPlanService
    {
        private readonly RoshettaDbContext _db;
        public MedicationPlanService(RoshettaDbContext db) => _db = db;

        public async Task<List<string>> GetMedicineOptionsAsync() =>
            await _db.Medicines.AsNoTracking().OrderBy(m => m.NameEn).Select(m => m.NameEn).Take(500).ToListAsync();

        public async Task<PlanFormVm> NewFormAsync() => new PlanFormVm { MedicineOptions = await GetMedicineOptionsAsync() };

        public async Task<List<PlanListItemVm>> GetAllAsync(int userId)
        {
            var rows = await _db.MedicationPlans.AsNoTracking()
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new
                {
                    p.PlanId, p.PlanName, p.StartDate, p.EndDate, p.Status,
                    Item = p.PlanItems.OrderBy(i => i.PlanItemId).Select(i => new
                    {
                        Name = i.MedicineNameEntered ?? i.Medicine.NameEn,
                        i.DoseAmount, i.DoseUnit
                    }).FirstOrDefault()
                })
                .ToListAsync();

            return rows.Select(r => new PlanListItemVm
            {
                Id = r.PlanId,
                MedicineName = r.Item?.Name ?? r.PlanName,
                Dosage = r.Item == null ? null : MedicationTime.FormatDose(r.Item.DoseAmount, r.Item.DoseUnit),
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                IsActive = r.Status == "Active"
            }).ToList();
        }

        public async Task<PlanDetailsVm?> GetDetailsAsync(int userId, int planId)
        {
            var plan = await _db.MedicationPlans.AsNoTracking()
                .Include(p => p.PlanItems).ThenInclude(i => i.Medicine)
                .Include(p => p.PlanItems).ThenInclude(i => i.Schedules).ThenInclude(s => s.ScheduleTimes)
                .Include(p => p.PlanItems).ThenInclude(i => i.Schedules).ThenInclude(s => s.Weekdays)
                .AsSplitQuery()
                .FirstOrDefaultAsync(p => p.PlanId == planId && p.UserId == userId);
            if (plan == null) return null;

            var item = plan.PlanItems.OrderBy(i => i.PlanItemId).FirstOrDefault();
            var dose = item == null ? "" : MedicationTime.FormatDose(item.DoseAmount, item.DoseUnit);
            var vm = new PlanDetailsVm
            {
                Plan = new PlanListItemVm
                {
                    Id = plan.PlanId,
                    MedicineName = item?.MedicineNameEntered ?? item?.Medicine.NameEn ?? plan.PlanName,
                    Dosage = dose,
                    StartDate = plan.StartDate,
                    EndDate = plan.EndDate,
                    IsActive = plan.Status == "Active"
                },
                Instructions = item?.Instructions
            };
            if (item != null)
            {
                vm.Schedules = item.Schedules.Where(s => s.IsActive)
                    .Select(s => new ScheduleVm
                    {
                        Id = s.ScheduleId,
                        PlanId = plan.PlanId,
                        TimeOfDay = s.ScheduleTimes.Select(t => t.LocalTime).DefaultIfEmpty(TimeSpan.Zero).Min(),
                        DoseAmount = dose,
                        Days = DaysMap.ToLabel(s.Weekdays.Select(w => w.DayOfWeek))
                    })
                    .OrderBy(s => s.TimeOfDay).ToList();
            }
            return vm;
        }

        public async Task<PlanFormVm?> GetForEditAsync(int userId, int planId)
        {
            var plan = await _db.MedicationPlans.AsNoTracking()
                .Include(p => p.PlanItems).ThenInclude(i => i.Medicine)
                .FirstOrDefaultAsync(p => p.PlanId == planId && p.UserId == userId);
            var item = plan?.PlanItems.OrderBy(i => i.PlanItemId).FirstOrDefault();
            if (plan == null || item == null) return null;
            return new PlanFormVm
            {
                Id = plan.PlanId,
                MedicineName = item.MedicineNameEntered ?? item.Medicine.NameEn,
                DoseAmount = item.DoseAmount,
                DoseUnit = item.DoseUnit,
                StartDate = plan.StartDate,
                EndDate = plan.EndDate,
                Instructions = item.Instructions,
                SupplyRemaining = item.SupplyRemaining,
                RefillThreshold = item.RefillThreshold,
                MedicineOptions = await GetMedicineOptionsAsync()
            };
        }

        private async Task<(Medicine? Medicine, string? Error)> ValidateAsync(PlanFormVm vm)
        {
            var name = (vm.MedicineName ?? "").Trim();
            if (name.Length == 0) return (null, "Enter the medicine name.");
            if (vm.DoseAmount is <= 0m) return (null, "The dose must be greater than zero.");
            if (vm.EndDate.HasValue && vm.EndDate.Value.Date < vm.StartDate.Date) return (null, "The end date must be after the start date.");
            var medicine = await _db.Medicines.FirstOrDefaultAsync(m => m.NameEn == name || m.NameAr == name);
            if (medicine == null) return (null, "Pick a medicine from the catalogue list.");
            return (medicine, null);
        }

        public async Task<ServiceResult> CreateAsync(int userId, PlanFormVm vm)
        {
            var (medicine, error) = await ValidateAsync(vm);
            if (medicine == null) return ServiceResult.Fail(error!);

            var tz = await _db.AppUsers.Where(u => u.UserId == userId).Select(u => u.TimeZone).FirstOrDefaultAsync();
            var plan = new MedicationPlan
            {
                UserId = userId,
                PlanName = medicine.NameEn,
                StartDate = vm.StartDate.Date,
                EndDate = vm.EndDate?.Date,
                Status = "Active",
                TimeZone = tz
            };
            plan.PlanItems.Add(new PlanItem
            {
                MedicineId = medicine.MedicineId,
                MedicineNameEntered = vm.MedicineName.Trim(),
                DoseAmount = vm.DoseAmount,
                DoseUnit = vm.DoseUnit,
                Instructions = vm.Instructions,
                SupplyRemaining = vm.SupplyRemaining,
                RefillThreshold = vm.RefillThreshold,
                IsActive = true
            });
            _db.MedicationPlans.Add(plan);
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> UpdateAsync(int userId, PlanFormVm vm)
        {
            var plan = await _db.MedicationPlans.Include(p => p.PlanItems)
                .FirstOrDefaultAsync(p => p.PlanId == vm.Id && p.UserId == userId);
            var item = plan?.PlanItems.OrderBy(i => i.PlanItemId).FirstOrDefault();
            if (plan == null || item == null) return ServiceResult.Fail("Plan not found.");

            var (medicine, error) = await ValidateAsync(vm);
            if (medicine == null) return ServiceResult.Fail(error!);

            plan.PlanName = medicine.NameEn;
            plan.StartDate = vm.StartDate.Date;
            plan.EndDate = vm.EndDate?.Date;
            item.MedicineId = medicine.MedicineId;
            item.MedicineNameEntered = vm.MedicineName.Trim();
            item.DoseAmount = vm.DoseAmount;
            item.DoseUnit = vm.DoseUnit;
            item.Instructions = vm.Instructions;
            item.SupplyRemaining = vm.SupplyRemaining;
            item.RefillThreshold = vm.RefillThreshold;
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        public async Task<bool> DeactivateAsync(int userId, int planId)
        {
            var plan = await _db.MedicationPlans
                .Include(p => p.PlanItems).ThenInclude(i => i.Schedules)
                .FirstOrDefaultAsync(p => p.PlanId == planId && p.UserId == userId);
            if (plan == null) return false;
            plan.Status = "Inactive";
            foreach (var item in plan.PlanItems)
            {
                item.IsActive = false;
                foreach (var s in item.Schedules) s.IsActive = false;
            }
            await _db.SaveChangesAsync();
            return true;
        }
    }
}
