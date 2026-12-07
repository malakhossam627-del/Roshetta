using System.ComponentModel.DataAnnotations;

namespace Roshetta.BLL.DTOs.Safety
{
    // ------------------------------------------------------------------
    // Shared
    // ------------------------------------------------------------------
    public record OperationResult(bool Success, string? Error = null, int Id = 0)
    {
        public static OperationResult Ok(int id = 0) => new(true, null, id);
        public static OperationResult Fail(string error) => new(false, error, 0);
    }

    // ------------------------------------------------------------------
    // AI Assistant
    // ------------------------------------------------------------------
    public record CitationDto(int Order, int ChunkId, int DocumentId, string DocumentTitle, string? SourceName, string Excerpt);

    public record MessageDto(
        int MessageId,
        string SenderType,
        string Content,
        string? SafetyStatus,
        DateTime CreatedAt,
        IReadOnlyList<CitationDto> Citations)
    {
        public bool IsUser => SenderType == SafetyConstants.SenderUser;
        public bool IsFlagged => SafetyStatus == SafetyConstants.MessageFlagged;
    }

    public record AssistantChatDto(int? ConversationId, IReadOnlyList<MessageDto> Messages);

    public record SendMessageResult(bool Success, string? Error, int ConversationId, MessageDto? UserMessage, MessageDto? AssistantMessage)
    {
        public static SendMessageResult Fail(string error, int conversationId = 0) => new(false, error, conversationId, null, null);
    }

    public record ConversationSummaryDto(
        int ConversationId,
        string Title,
        DateTime CreatedAt,
        DateTime LastActivity,
        int MessageCount,
        int FlagCount,
        string Status);

    public class SendMessageInput
    {
        public int? ConversationId { get; set; }

        [Required(ErrorMessage = "Please type a message.")]
        [StringLength(1000, ErrorMessage = "Message is too long (max 1000 characters).")]
        public string Message { get; set; } = string.Empty;
    }

    // ------------------------------------------------------------------
    // Interaction checker
    // ------------------------------------------------------------------
    public record PlanItemOptionDto(int PlanItemId, int MedicineId, string DisplayName, string? DoseText, string PlanName);

    public record MedicineOptionDto(int MedicineId, string NameEn, string NameAr, string? PrescriptionType);

    public class InteractionCheckInput
    {
        public List<int> PlanItemIds { get; set; } = new();
        public List<int> MedicineIds { get; set; } = new();
    }

    public class InteractionCheckPageModel
    {
        public IReadOnlyList<PlanItemOptionDto> PlanItems { get; set; } = Array.Empty<PlanItemOptionDto>();
        public IReadOnlyList<MedicineOptionDto> Medicines { get; set; } = Array.Empty<MedicineOptionDto>();
        public InteractionCheckInput Input { get; set; } = new();
    }

    public record InteractionFindingDto(
        int ResultId,
        string Severity,
        int SeverityRank,
        string Title,
        string Explanation,
        string? SourceReference);

    public record InteractionRunResult(
        bool Success,
        string? Error,
        int CheckId,
        int FindingCount,
        string? TopSeverity,
        string RuleSetVersion,
        IReadOnlyList<InteractionFindingDto> Findings)
    {
        public static InteractionRunResult Fail(string error) =>
            new(false, error, 0, 0, null, string.Empty, Array.Empty<InteractionFindingDto>());
    }

    public record InteractionCheckItemDto(string Name, string? NameAr, bool FromPlan, IReadOnlyList<string> Ingredients);

    public record InteractionResultDto(
        int CheckId,
        DateTime CheckedAt,
        string RuleSetVersion,
        string? Summary,
        IReadOnlyList<InteractionCheckItemDto> Items,
        IReadOnlyList<InteractionFindingDto> Findings)
    {
        public string? TopSeverity => Findings.Count == 0 ? null : Findings.OrderByDescending(f => f.SeverityRank).First().Severity;
    }

    public record InteractionHistoryItemDto(
        int CheckId,
        DateTime CheckedAt,
        string? Summary,
        int MedicineCount,
        int FindingCount,
        string? TopSeverity);

    // ------------------------------------------------------------------
    // Knowledge base
    // ------------------------------------------------------------------
    public record KbDocumentListItemDto(
        int DocumentId,
        string Title,
        string? SourceName,
        string? Language,
        string? Version,
        string Status,
        int ChunkCount,
        DateTime? PublishedAt);

    public record KbChunkDto(int ChunkId, int ChunkIndex, string Content);

    public record KbDocumentDetailDto(
        int DocumentId,
        string Title,
        string? SourceName,
        string? SourceUrl,
        string? Language,
        string? Version,
        string Status,
        string? ReviewedBy,
        DateTime? ReviewedAt,
        DateTime? PublishedAt,
        int CitationCount,
        IReadOnlyList<KbChunkDto> Chunks)
    {
        public bool IsPublished => PublishedAt.HasValue;
    }

    public class KbDocumentInput
    {
        [Required(ErrorMessage = "Title is required.")]
        [StringLength(500)]
        public string Title { get; set; } = string.Empty;

        [StringLength(255)]
        [Display(Name = "Source name")]
        public string? SourceName { get; set; }

        [StringLength(1000)]
        [Url(ErrorMessage = "Enter a valid URL (https://...).")]
        [Display(Name = "Source URL")]
        public string? SourceUrl { get; set; }

        [Required]
        [RegularExpression("en|ar", ErrorMessage = "Language must be English or Arabic.")]
        public string Language { get; set; } = "en";

        [StringLength(50)]
        public string? Version { get; set; } = "1.0";

        [Required(ErrorMessage = "Content is required.")]
        public string Content { get; set; } = string.Empty;

        /// <summary>True when assistant answers already cite this document, so its text can no longer change.</summary>
        public bool ContentLocked { get; set; }
    }

    // ------------------------------------------------------------------
    // Safety flags
    // ------------------------------------------------------------------
    public record SafetyFlagListItemDto(
        int SafetyFlagId,
        string FlagType,
        string? Severity,
        string Status,
        string UserName,
        string MessageExcerpt,
        DateTime CreatedAt,
        bool HasInteractionCheck);

    public class SafetyFlagIndexDto
    {
        public IReadOnlyList<SafetyFlagListItemDto> Items { get; set; } = Array.Empty<SafetyFlagListItemDto>();
        public int OpenCount { get; set; }
        public int ResolvedCount { get; set; }
        public int DismissedCount { get; set; }
        public string StatusFilter { get; set; } = "Open";
        public string SeverityFilter { get; set; } = "All";
    }

    public record ConversationContextMessageDto(int MessageId, string SenderType, string Content, DateTime CreatedAt, bool IsTarget);

    public record SafetyFlagDetailDto(
        int SafetyFlagId,
        string FlagType,
        string? Severity,
        string? Reason,
        string Status,
        string UserName,
        int ConversationId,
        DateTime CreatedAt,
        string? ReviewedBy,
        DateTime? ReviewedAt,
        int? InteractionCheckId,
        string? InteractionSummary,
        IReadOnlyList<ConversationContextMessageDto> Context)
    {
        public bool IsOpen => Status == SafetyConstants.FlagOpen;
    }

    public class ResolveFlagInput
    {
        [Required]
        public int SafetyFlagId { get; set; }

        [Required]
        [RegularExpression("Resolved|Dismissed")]
        public string Outcome { get; set; } = SafetyConstants.FlagResolved;
    }
}
