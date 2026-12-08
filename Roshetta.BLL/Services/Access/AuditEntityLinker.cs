namespace Roshetta.BLL.Services.Access
{
    /// <summary>Where an audit row's entity can be opened in the UI. Null when there is no screen for it.</summary>
    public static class AuditEntityLinker
    {
        public static string? Url(string? entityType, int entityId)
        {
            return entityType switch
            {
                // There is no per-user page; the list is the closest screen (callers can add ?search=<email>).
                "AppUser" => "/UserAdmin",
                "KbDocument" => $"/KnowledgeBase/Details/{entityId}",
                "SafetyFlag" => $"/SafetyFlags/Details/{entityId}",
                "Medicine" => $"/MedicineAdmin/Details/{entityId}",
                "CustomerOrder" => $"/PharmacistOrders/Details/{entityId}",
                "Inventory" => "/Inventory",
                "InteractionCheck" => $"/Interaction/Result/{entityId}",
                _ => null
            };
        }
    }
}
