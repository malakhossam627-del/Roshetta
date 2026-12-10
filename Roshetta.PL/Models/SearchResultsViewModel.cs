using Roshetta.BLL.ViewModels;

namespace Roshetta.PL.Models
{
    /// <summary>
    /// What the header search found: medicines from the catalogue, and for a signed-in account its own
    /// medication plans and orders.
    /// </summary>
    public class SearchResultsViewModel
    {
        /// <summary>The words that were searched for, already trimmed.</summary>
        public string Term { get; set; } = string.Empty;

        /// <summary>Every medicine that matched, of which <see cref="Medicines"/> holds the first few.</summary>
        public int MedicineTotalCount { get; set; }

        /// <summary>The first few matching medicines, enough to show what was found.</summary>
        public List<CatalogItemViewModel> Medicines { get; set; } = new();

        /// <summary>The signed-in account's plans whose name matched.</summary>
        public List<PlanSearchResult> Plans { get; set; } = new();

        /// <summary>The signed-in account's orders whose number matched.</summary>
        public List<OrderSearchResult> Orders { get; set; } = new();

        /// <summary>True when someone is signed in, so an empty plans or orders section is theirs.</summary>
        public bool IsSignedIn { get; set; }

        public bool HasResults => Medicines.Count > 0 || Plans.Count > 0 || Orders.Count > 0;
    }

    /// <summary>One of the account's medication plans, as the search page lists it.</summary>
    public class PlanSearchResult
    {
        public int PlanId { get; set; }
        public string PlanName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    /// <summary>One of the account's orders, as the search page lists it.</summary>
    public class OrderSearchResult
    {
        public int OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
