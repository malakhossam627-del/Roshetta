namespace Roshetta.BLL.Services.Safety
{
    /// <summary>One reviewed knowledge-base excerpt the assistant is allowed to answer from.</summary>
    public sealed record AssistantAnswerSource(int Order, int ChunkId, string DocumentTitle, string? SourceName, string Content);

    /// <summary>One finding of the approved interaction ruleset (already shown to the user by the app).</summary>
    public sealed record AssistantAnswerFinding(string Severity, string Title, string Explanation);

    /// <summary>
    /// Everything the answer service is allowed to see: the user's question plus the safety context the
    /// screener and the interaction ruleset already decided. The raw, unscreened text is never passed alone.
    /// </summary>
    public sealed record AssistantAnswerRequest(
        string Question,
        bool IsArabic,
        IReadOnlyList<string> AlreadyShownSafetyLines,
        IReadOnlyList<AssistantAnswerSource> Sources,
        IReadOnlyList<AssistantAnswerFinding> Findings);

    /// <summary>A grounded answer and the excerpt numbers it actually used.</summary>
    public sealed record AssistantAnswer(string Text, IReadOnlyList<int> UsedSourceOrders);

    /// <summary>
    /// Writes the informative part of an assistant reply: from the retrieved excerpts when any were found,
    /// from general knowledge when none were (the request then carries an empty source list).
    /// Implementations must never be the safety gate: they only answer, and they give up quietly.
    /// </summary>
    public interface IAssistantAnswerService
    {
        /// <summary>
        /// Returns null when no usable answer can be produced: module disabled, no API key, timeout, HTTP
        /// error, empty reply, or a reply that fails the safety post-check.
        /// The caller then falls back to the deterministic template composer, so the assistant always answers.
        /// </summary>
        Task<AssistantAnswer?> TryAnswerAsync(AssistantAnswerRequest request, CancellationToken ct = default);
    }
}
