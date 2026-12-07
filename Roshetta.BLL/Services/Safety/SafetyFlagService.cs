using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.DTOs.Safety;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Core;

namespace Roshetta.BLL.Services.Safety
{
    public class SafetyFlagService : ISafetyFlagService
    {
        private readonly RoshettaDbContext _db;

        public SafetyFlagService(RoshettaDbContext db)
        {
            _db = db;
        }

        public async Task<SafetyFlagIndexDto> GetIndexAsync(string? status, string? severity, CancellationToken ct = default)
        {
            var statusFilter = string.IsNullOrWhiteSpace(status) ? SafetyConstants.FlagOpen : status;
            var severityFilter = string.IsNullOrWhiteSpace(severity) ? "All" : severity;

            var query = _db.SafetyFlags.AsNoTracking().AsQueryable();
            if (statusFilter != "All") query = query.Where(f => f.Status == statusFilter);
            if (severityFilter != "All") query = query.Where(f => f.Severity == severityFilter);

            var rows = await query
                .OrderByDescending(f => f.CreatedAt)
                .Take(200)
                .Select(f => new
                {
                    f.SafetyFlagId,
                    f.FlagType,
                    f.Severity,
                    f.Status,
                    UserName = f.User.FullName,
                    Content = f.Message.Content,
                    f.CreatedAt,
                    HasCheck = f.InteractionCheckId != null
                })
                .ToListAsync(ct);

            // Open first, then most severe, then newest.
            var items = rows
                .OrderBy(r => r.Status == SafetyConstants.FlagOpen ? 0 : 1)
                .ThenByDescending(r => SeverityRank.Of(r.Severity))
                .ThenByDescending(r => r.CreatedAt)
                .Select(r => new SafetyFlagListItemDto(
                    r.SafetyFlagId, r.FlagType, r.Severity, r.Status, r.UserName,
                    SafetyText.Truncate(r.Content, 110), r.CreatedAt, r.HasCheck))
                .ToList();

            var counts = await _db.SafetyFlags.AsNoTracking()
                .GroupBy(f => f.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            return new SafetyFlagIndexDto
            {
                Items = items,
                OpenCount = counts.Where(c => c.Status == SafetyConstants.FlagOpen).Sum(c => c.Count),
                ResolvedCount = counts.Where(c => c.Status == SafetyConstants.FlagResolved).Sum(c => c.Count),
                DismissedCount = counts.Where(c => c.Status == SafetyConstants.FlagDismissed).Sum(c => c.Count),
                StatusFilter = statusFilter,
                SeverityFilter = severityFilter
            };
        }

        public async Task<SafetyFlagDetailDto?> GetDetailsAsync(int id, CancellationToken ct = default)
        {
            var flag = await _db.SafetyFlags.AsNoTracking()
                .Include(f => f.User)
                .Include(f => f.ReviewedByUser)
                .Include(f => f.InteractionCheck)
                .FirstOrDefaultAsync(f => f.SafetyFlagId == id, ct);
            if (flag == null) return null;

            var messages = await _db.Messages.AsNoTracking()
                .Where(m => m.ConversationId == flag.ConversationId)
                .OrderBy(m => m.CreatedAt).ThenBy(m => m.MessageId)
                .Take(60)
                .ToListAsync(ct);

            var context = messages
                .Select(m => new ConversationContextMessageDto(m.MessageId, m.SenderType, m.Content, m.CreatedAt, m.MessageId == flag.MessageId))
                .ToList();

            return new SafetyFlagDetailDto(
                flag.SafetyFlagId,
                flag.FlagType,
                flag.Severity,
                flag.Reason,
                flag.Status,
                flag.User.FullName,
                flag.ConversationId,
                flag.CreatedAt,
                flag.ReviewedByUser?.FullName,
                flag.ReviewedAt,
                flag.InteractionCheckId,
                flag.InteractionCheck?.ResultSummary,
                context);
        }

        public async Task<OperationResult> ResolveAsync(int id, string outcome, int reviewerUserId, CancellationToken ct = default)
        {
            if (outcome != SafetyConstants.FlagResolved && outcome != SafetyConstants.FlagDismissed)
                return OperationResult.Fail("Unknown outcome.");

            var flag = await _db.SafetyFlags.FirstOrDefaultAsync(f => f.SafetyFlagId == id, ct);
            if (flag == null) return OperationResult.Fail("Safety flag not found.");
            if (flag.Status != SafetyConstants.FlagOpen) return OperationResult.Fail("This flag has already been reviewed.");

            flag.Status = outcome;
            flag.ReviewedByUserId = reviewerUserId;
            flag.ReviewedAt = DateTime.UtcNow;

            _db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = reviewerUserId,
                Action = "SafetyFlag." + outcome,
                EntityType = "SafetyFlag",
                EntityId = flag.SafetyFlagId
            });

            await _db.SaveChangesAsync(ct);
            return OperationResult.Ok(flag.SafetyFlagId);
        }
    }
}
