using Microsoft.EntityFrameworkCore;
using Roshetta.BLL.DTOs.Safety;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Core;
using Rosetta.DAL.Entites.KnowledgeBase;

namespace Roshetta.BLL.Services.Safety
{
    public class KnowledgeBaseService : IKnowledgeBaseService
    {
        private readonly RoshettaDbContext _db;

        public KnowledgeBaseService(RoshettaDbContext db)
        {
            _db = db;
        }

        public async Task<IReadOnlyList<KbDocumentListItemDto>> ListAsync(string? search, string? status, CancellationToken ct = default)
        {
            var query = _db.KbDocuments.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(d => d.Title.Contains(term) || (d.SourceName != null && d.SourceName.Contains(term)));
            }

            if (status == "Published") query = query.Where(d => d.PublishedAt != null);
            else if (status == "Draft") query = query.Where(d => d.PublishedAt == null);

            var rows = await query
                .OrderByDescending(d => d.DocumentId)
                .Select(d => new
                {
                    d.DocumentId,
                    d.Title,
                    d.SourceName,
                    d.Language,
                    d.Version,
                    d.PublishedAt,
                    ChunkCount = d.Chunks.Count
                })
                .ToListAsync(ct);

            return rows
                .Select(r => new KbDocumentListItemDto(
                    r.DocumentId, r.Title, r.SourceName, r.Language, r.Version,
                    r.PublishedAt.HasValue ? "Published" : "Draft",
                    r.ChunkCount, r.PublishedAt))
                .ToList();
        }

        public async Task<KbDocumentDetailDto?> GetAsync(int id, CancellationToken ct = default)
        {
            var doc = await _db.KbDocuments.AsNoTracking()
                .Include(d => d.ReviewedByUser)
                .Include(d => d.Chunks)
                .FirstOrDefaultAsync(d => d.DocumentId == id, ct);
            if (doc == null) return null;

            var citationCount = await _db.MessageCitations.CountAsync(mc => mc.Chunk.DocumentId == id, ct);

            return new KbDocumentDetailDto(
                doc.DocumentId,
                doc.Title,
                doc.SourceName,
                doc.SourceUrl,
                doc.Language,
                doc.Version,
                doc.PublishedAt.HasValue ? "Published" : "Draft",
                doc.ReviewedByUser?.FullName,
                doc.ReviewedAt,
                doc.PublishedAt,
                citationCount,
                doc.Chunks.OrderBy(c => c.ChunkIndex).Select(c => new KbChunkDto(c.ChunkId, c.ChunkIndex, c.Content)).ToList());
        }

        public async Task<KbDocumentInput?> GetForEditAsync(int id, CancellationToken ct = default)
        {
            var doc = await _db.KbDocuments.AsNoTracking()
                .Include(d => d.Chunks)
                .FirstOrDefaultAsync(d => d.DocumentId == id, ct);
            if (doc == null) return null;

            var cited = await _db.MessageCitations.AnyAsync(mc => mc.Chunk.DocumentId == id, ct);

            return new KbDocumentInput
            {
                Title = doc.Title,
                SourceName = doc.SourceName,
                SourceUrl = doc.SourceUrl,
                Language = doc.Language ?? "en",
                Version = doc.Version,
                Content = string.Join("\n\n", doc.Chunks.OrderBy(c => c.ChunkIndex).Select(c => c.Content)),
                ContentLocked = cited
            };
        }

        public async Task<OperationResult> CreateAsync(KbDocumentInput input, int userId, CancellationToken ct = default)
        {
            var pieces = KbChunker.Split(input.Content);
            if (pieces.Count == 0) return OperationResult.Fail("Content cannot be empty.");

            var doc = new KbDocument
            {
                Title = input.Title.Trim(),
                SourceName = Clean(input.SourceName),
                SourceUrl = Clean(input.SourceUrl),
                Language = input.Language,
                Version = Clean(input.Version) ?? "1.0",
                ReviewStatus = SafetyConstants.KbDraft
            };

            for (var i = 0; i < pieces.Count; i++)
            {
                doc.Chunks.Add(new KbChunk { ChunkIndex = i, Content = pieces[i] });
            }

            _db.KbDocuments.Add(doc);
            await _db.SaveChangesAsync(ct);

            _db.AuditLogs.Add(new AuditLog { ActorUserId = userId, Action = "KbDocument.Create", EntityType = "KbDocument", EntityId = doc.DocumentId });
            await _db.SaveChangesAsync(ct);

            return OperationResult.Ok(doc.DocumentId);
        }

        public async Task<OperationResult> UpdateAsync(int id, KbDocumentInput input, int userId, CancellationToken ct = default)
        {
            var doc = await _db.KbDocuments.Include(d => d.Chunks).FirstOrDefaultAsync(d => d.DocumentId == id, ct);
            if (doc == null) return OperationResult.Fail("Document not found.");

            // Once an assistant answer cites a chunk, the text it relied on must not change (audit trail).
            var locked = await _db.MessageCitations.AnyAsync(mc => mc.Chunk.DocumentId == id, ct);

            doc.Title = input.Title.Trim();
            doc.SourceName = Clean(input.SourceName);
            doc.SourceUrl = Clean(input.SourceUrl);
            doc.Language = input.Language;
            doc.Version = Clean(input.Version) ?? doc.Version;

            if (!locked)
            {
                var pieces = KbChunker.Split(input.Content);
                if (pieces.Count == 0) return OperationResult.Fail("Content cannot be empty.");

                _db.KbChunks.RemoveRange(doc.Chunks.ToList());
                for (var i = 0; i < pieces.Count; i++)
                {
                    doc.Chunks.Add(new KbChunk { ChunkIndex = i, Content = pieces[i] });
                }
            }

            // Any edit sends the document back for pharmacist review.
            doc.ReviewStatus = SafetyConstants.KbDraft;
            doc.ReviewedByUserId = null;
            doc.ReviewedAt = null;
            doc.PublishedAt = null;

            _db.AuditLogs.Add(new AuditLog { ActorUserId = userId, Action = "KbDocument.Update", EntityType = "KbDocument", EntityId = doc.DocumentId });
            await _db.SaveChangesAsync(ct);

            return OperationResult.Ok(doc.DocumentId);
        }

        public async Task<OperationResult> PublishAsync(int id, int userId, CancellationToken ct = default)
        {
            var doc = await _db.KbDocuments.Include(d => d.Chunks).FirstOrDefaultAsync(d => d.DocumentId == id, ct);
            if (doc == null) return OperationResult.Fail("Document not found.");
            if (doc.PublishedAt.HasValue) return OperationResult.Fail("This document is already published.");
            if (doc.Chunks.Count == 0) return OperationResult.Fail("A document without content cannot be published.");

            var now = DateTime.UtcNow;
            doc.ReviewStatus = SafetyConstants.KbApproved;
            doc.ReviewedByUserId = userId;
            doc.ReviewedAt = now;
            doc.PublishedAt = now;

            _db.AuditLogs.Add(new AuditLog { ActorUserId = userId, Action = "KbDocument.Publish", EntityType = "KbDocument", EntityId = doc.DocumentId });
            await _db.SaveChangesAsync(ct);

            return OperationResult.Ok(doc.DocumentId);
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
