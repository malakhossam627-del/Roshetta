using System.ComponentModel.DataAnnotations;

namespace Roshetta.BLL.DTOs.Access
{
    /// <summary>The three roles the application recognises. Role names are also the claim values in the auth cookie.</summary>
    public static class AccessRoles
    {
        public const string Customer = "Customer";
        public const string Pharmacist = "Pharmacist";
        public const string Admin = "Admin";

        public static readonly IReadOnlyList<string> All = new[] { Customer, Pharmacist, Admin };

        public static bool IsKnown(string? role) =>
            !string.IsNullOrWhiteSpace(role) && All.Contains(role, StringComparer.OrdinalIgnoreCase);
    }

    // ------------------------------------------------------------------
    // User administration
    // ------------------------------------------------------------------
    public class UserAdminRowDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();

        public string RoleLabel => Roles.Count == 0 ? "No role" : string.Join(" + ", Roles);
        public bool IsAdmin => Roles.Contains(AccessRoles.Admin);
        public bool IsPharmacist => Roles.Contains(AccessRoles.Pharmacist);
    }

    public class UserAdminIndexDto
    {
        public IReadOnlyList<UserAdminRowDto> Users { get; set; } = Array.Empty<UserAdminRowDto>();
        public IReadOnlyList<string> Roles { get; set; } = AccessRoles.All;
        public string? Search { get; set; }
        public string Role { get; set; } = "All";

        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int Admins { get; set; }
        public int Pharmacists { get; set; }
        public int Customers { get; set; }
    }

    public class ChangeRoleInput
    {
        [Required]
        public int UserId { get; set; }

        [Required(ErrorMessage = "Choose a role.")]
        public string Role { get; set; } = string.Empty;
    }

    // ------------------------------------------------------------------
    // Audit log
    // ------------------------------------------------------------------
    public class AuditLogRowDto
    {
        public int AuditLogId { get; set; }
        public int ActorUserId { get; set; }
        public string ActorName { get; set; } = string.Empty;
        public string ActorEmail { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public int EntityId { get; set; }
        public DateTime OccurredAt { get; set; }
        public string? EntityUrl { get; set; }
    }

    public class AuditLogIndexDto
    {
        public IReadOnlyList<AuditLogRowDto> Entries { get; set; } = Array.Empty<AuditLogRowDto>();
        public IReadOnlyList<string> Actions { get; set; } = Array.Empty<string>();
        public string? Search { get; set; }
        public string Action { get; set; } = "All";
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int TotalMatches { get; set; }
        public int Shown { get; set; }
    }

    public class AuditLogDetailDto
    {
        public int AuditLogId { get; set; }
        public int ActorUserId { get; set; }
        public string ActorName { get; set; } = string.Empty;
        public string ActorEmail { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public int EntityId { get; set; }
        public DateTime OccurredAt { get; set; }
        public string? EntityUrl { get; set; }
        public string? EntitySummary { get; set; }
    }

    // ------------------------------------------------------------------
    // Result of a write
    // ------------------------------------------------------------------
    public class AccessResult
    {
        public bool Success { get; init; }
        public string? Error { get; init; }
        public string? Message { get; init; }

        public static AccessResult Ok(string? message = null) => new() { Success = true, Message = message };
        public static AccessResult Fail(string error) => new() { Success = false, Error = error };
    }
}
