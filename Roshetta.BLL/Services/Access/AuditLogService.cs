using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.DTOs.Access;
using Rosetta.DAL.Data.Contexts;

namespace Roshetta.BLL.Services.Access
{
    public class AuditLogService : IAuditLogService
    {
        private const int MaxRows = 200;

        private readonly RoshettaDbContext _db;

        public AuditLogService(RoshettaDbContext db)
        {
            _db = db;
        }

        public async Task<AuditLogIndexDto> GetIndexAsync(string? search, string? action, DateTime? from, DateTime? to, CancellationToken ct = default)
        {
            var term = search?.Trim().ToLowerInvariant();
            var actionFilter = string.IsNullOrWhiteSpace(action) ? "All" : action.Trim();

            var query = _db.AuditLogs.AsNoTracking();

            if (actionFilter != "All")
                query = query.Where(a => a.Action == actionFilter);

            if (from.HasValue)
                query = query.Where(a => a.OccurredAt >= from.Value.Date);

            if (to.HasValue)
            {
                var end = to.Value.Date.AddDays(1);
                query = query.Where(a => a.OccurredAt < end);
            }

            if (!string.IsNullOrEmpty(term))
            {
                // Match the person by name or email, then match the row against those ids. Two plain queries
                // instead of a join through the navigation, so this behaves the same on InMemory and SQL Server.
                var matchingUsers = await _db.AppUsers.AsNoTracking()
                    .Where(u => u.FullName.ToLower().Contains(term) || u.Email.ToLower().Contains(term))
                    .Select(u => u.UserId)
                    .ToListAsync(ct);

                query = query.Where(a =>
                    a.Action.ToLower().Contains(term) ||
                    a.EntityType.ToLower().Contains(term) ||
                    matchingUsers.Contains(a.ActorUserId));
            }

            var total = await query.CountAsync(ct);

            var rows = await query
                .OrderByDescending(a => a.OccurredAt).ThenByDescending(a => a.AuditLogId)
                .Take(MaxRows)
                .Select(a => new
                {
                    a.AuditLogId,
                    a.ActorUserId,
                    a.Action,
                    a.EntityType,
                    a.EntityId,
                    a.OccurredAt
                })
                .ToListAsync(ct);

            var actorIds = rows.Select(r => r.ActorUserId).Distinct().ToList();
            var actors = await _db.AppUsers.AsNoTracking()
                .Where(u => actorIds.Contains(u.UserId))
                .Select(u => new { u.UserId, u.FullName, u.Email })
                .ToListAsync(ct);
            var actorsById = actors.ToDictionary(a => a.UserId);

            var entries = rows.Select(r =>
            {
                actorsById.TryGetValue(r.ActorUserId, out var actor);
                return new AuditLogRowDto
                {
                    AuditLogId = r.AuditLogId,
                    ActorUserId = r.ActorUserId,
                    ActorName = actor?.FullName ?? "Unknown account",
                    ActorEmail = actor?.Email ?? string.Empty,
                    Action = r.Action,
                    EntityType = r.EntityType,
                    EntityId = r.EntityId,
                    OccurredAt = r.OccurredAt,
                    EntityUrl = AuditEntityLinker.Url(r.EntityType, r.EntityId)
                };
            }).ToList();

            var actions = await _db.AuditLogs.AsNoTracking()
                .Select(a => a.Action)
                .Distinct()
                .OrderBy(a => a)
                .ToListAsync(ct);

            return new AuditLogIndexDto
            {
                Entries = entries,
                Actions = actions,
                Search = search,
                Action = actionFilter,
                From = from,
                To = to,
                TotalMatches = total,
                Shown = entries.Count
            };
        }

        public async Task<AuditLogDetailDto?> GetDetailsAsync(int id, CancellationToken ct = default)
        {
            var row = await _db.AuditLogs.AsNoTracking()
                .Include(a => a.ActorUser)
                .Where(a => a.AuditLogId == id)
                .Select(a => new AuditLogDetailDto
                {
                    AuditLogId = a.AuditLogId,
                    ActorUserId = a.ActorUserId,
                    ActorName = a.ActorUser.FullName,
                    ActorEmail = a.ActorUser.Email,
                    Action = a.Action,
                    EntityType = a.EntityType,
                    EntityId = a.EntityId,
                    OccurredAt = a.OccurredAt
                })
                .FirstOrDefaultAsync(ct);

            if (row == null) return null;

            row.EntityUrl = AuditEntityLinker.Url(row.EntityType, row.EntityId);
            var (summary, email) = await SummariseAsync(row.EntityType, row.EntityId, ct);
            row.EntitySummary = summary;

            // Point the user link at the account the row is about, not the admin who did it.
            if (row.EntityType == "AppUser" && !string.IsNullOrEmpty(email))
                row.EntityUrl = $"/UserAdmin?search={Uri.EscapeDataString(email)}";

            return row;
        }

        /// <summary>A short, human line about what the row points at, so the reviewer does not have to open every link.</summary>
        private async Task<(string? Summary, string? Email)> SummariseAsync(string entityType, int entityId, CancellationToken ct)
        {
            switch (entityType)
            {
                case "AppUser":
                {
                    var user = await _db.AppUsers.AsNoTracking()
                        .Where(u => u.UserId == entityId)
                        .Select(u => new { u.FullName, u.Email })
                        .FirstOrDefaultAsync(ct);
                    return user == null ? (null, null) : ($"{user.FullName} ({user.Email})", user.Email);
                }

                case "KbDocument":
                    return (await _db.KbDocuments.AsNoTracking()
                        .Where(d => d.DocumentId == entityId)
                        .Select(d => d.Title)
                        .FirstOrDefaultAsync(ct), null);

                case "SafetyFlag":
                    return (await _db.SafetyFlags.AsNoTracking()
                        .Where(f => f.SafetyFlagId == entityId)
                        .Select(f => f.FlagType + " · " + f.Severity)
                        .FirstOrDefaultAsync(ct), null);

                case "Medicine":
                    return (await _db.Medicines.AsNoTracking()
                        .Where(m => m.MedicineId == entityId)
                        .Select(m => m.NameEn)
                        .FirstOrDefaultAsync(ct), null);

                default:
                    return (null, null);
            }
        }
    }
}
