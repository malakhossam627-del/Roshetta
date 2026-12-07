using System.ComponentModel.DataAnnotations;

namespace Roshetta.BLL.ViewModels.Medication
{
    public class PlanListItemVm
    {
        public int Id { get; set; }
        public string MedicineName { get; set; } = "";
        public string? Dosage { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; }
    }

    public class PlanFormVm
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Enter the medicine name")] public string MedicineName { get; set; } = "";
        public decimal? DoseAmount { get; set; }
        public string? DoseUnit { get; set; }
        [Required, DataType(DataType.Date)] public DateTime StartDate { get; set; } = DateTime.Today;
        [DataType(DataType.Date)] public DateTime? EndDate { get; set; }
        public string? Instructions { get; set; }
        public decimal? SupplyRemaining { get; set; }
        public decimal? RefillThreshold { get; set; }
        public List<string>? MedicineOptions { get; set; }
    }

    public class ScheduleVm
    {
        public int Id { get; set; }
        public int PlanId { get; set; }
        public TimeSpan TimeOfDay { get; set; }
        public string DoseAmount { get; set; } = "";
        public string Days { get; set; } = "Every day";
    }

    public class PlanDetailsVm
    {
        public PlanListItemVm Plan { get; set; } = new();
        public string? Instructions { get; set; }
        public List<ScheduleVm> Schedules { get; set; } = new();
    }

    public class ScheduleFormVm
    {
        public int Id { get; set; }
        public int PlanId { get; set; }
        [Required, DataType(DataType.Time)] public TimeSpan TimeOfDay { get; set; } = new TimeSpan(8, 0, 0);
        public string Days { get; set; } = "Every day";
    }

    public class DoseEventVm
    {
        public int Id { get; set; }
        public string MedicineName { get; set; } = "";
        public string DoseText { get; set; } = "";
        public DateTime ScheduledAt { get; set; }
        public string Status { get; set; } = "Pending";
    }

    public class TodayVm
    {
        public DateTime Date { get; set; } = DateTime.Today;
        public List<DoseEventVm> Events { get; set; } = new();
    }

    public class RefillAlertVm
    {
        public int Id { get; set; }
        public string MedicineName { get; set; } = "";
        public int DaysLeft { get; set; }
    }

    public class NotificationVm
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Message { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
    }
}
