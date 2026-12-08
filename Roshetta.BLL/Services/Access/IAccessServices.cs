using Roshetta.BLL.DTOs.Access;

namespace Roshetta.BLL.Services.Access
{
    public interface IUserAdminService
    {
        Task<UserAdminIndexDto> GetIndexAsync(string? search, string? role, CancellationToken ct = default);

        /// <summary>Replaces the user's roles with the one given. Writes an audit row.</summary>
        Task<AccessResult> ChangeRoleAsync(int userId, string role, int actorUserId, CancellationToken ct = default);

        /// <summary>Deactivates the account (no delete). Writes an audit row.</summary>
        Task<AccessResult> DeactivateAsync(int userId, int actorUserId, CancellationToken ct = default);
    }

    public interface IAuditLogService
    {
        Task<AuditLogIndexDto> GetIndexAsync(string? search, string? action, DateTime? from, DateTime? to, CancellationToken ct = default);
        Task<AuditLogDetailDto?> GetDetailsAsync(int id, CancellationToken ct = default);
    }
}
