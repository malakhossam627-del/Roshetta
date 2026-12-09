using Roshetta.BLL.DTOs.Safety;

namespace Roshetta.BLL.Services.Safety
{
    public interface IAssistantService
    {
        /// <summary>Returns null when <paramref name="conversationId"/> does not exist or is not owned by the user.</summary>
        Task<AssistantChatDto?> GetChatAsync(int userId, int? conversationId, bool startNew, CancellationToken ct = default);

        Task<SendMessageResult> SendMessageAsync(int userId, int? conversationId, string message, CancellationToken ct = default);

        Task<IReadOnlyList<ConversationSummaryDto>> GetHistoryAsync(int userId, CancellationToken ct = default);
    }

    public interface IInteractionService
    {
        Task<InteractionCheckPageModel> GetCheckPageAsync(int userId, CancellationToken ct = default);

        Task<InteractionRunResult> RunCheckAsync(
            int userId,
            IReadOnlyCollection<int> planItemIds,
            IReadOnlyCollection<int> medicineIds,
            CancellationToken ct = default);

        /// <summary>Returns null when the check does not exist or belongs to someone else (staff can see all).</summary>
        Task<InteractionResultDto?> GetResultAsync(int checkId, int userId, bool isStaff, CancellationToken ct = default);

        Task<IReadOnlyList<InteractionHistoryItemDto>> GetHistoryAsync(int userId, CancellationToken ct = default);
    }

    public interface IKnowledgeBaseService
    {
        Task<IReadOnlyList<KbDocumentListItemDto>> ListAsync(string? search, string? status, CancellationToken ct = default);
        Task<KbDocumentDetailDto?> GetAsync(int id, CancellationToken ct = default);
        Task<KbDocumentInput?> GetForEditAsync(int id, CancellationToken ct = default);
        Task<OperationResult> CreateAsync(KbDocumentInput input, int userId, CancellationToken ct = default);
        Task<OperationResult> UpdateAsync(int id, KbDocumentInput input, int userId, CancellationToken ct = default);
        Task<OperationResult> PublishAsync(int id, int userId, CancellationToken ct = default);
    }

    public interface ISafetyFlagService
    {
        Task<SafetyFlagIndexDto> GetIndexAsync(string? status, string? severity, CancellationToken ct = default);
        Task<SafetyFlagDetailDto?> GetDetailsAsync(int id, CancellationToken ct = default);
        Task<OperationResult> ResolveAsync(int id, string outcome, int reviewerUserId, CancellationToken ct = default);
    }
}
