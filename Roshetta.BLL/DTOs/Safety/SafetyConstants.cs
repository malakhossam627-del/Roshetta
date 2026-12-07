namespace Roshetta.BLL.DTOs.Safety
{
    /// <summary>
    /// String values stored in the Module 6 (AI Assistant & Medication Safety) tables.
    /// Kept in one place so controllers, services and views never use magic strings.
    /// </summary>
    public static class SafetyConstants
    {
        // Message.SenderType
        public const string SenderUser = "User";
        public const string SenderAssistant = "Assistant";

        // Message.SafetyStatus
        public const string MessageSafe = "Safe";
        public const string MessageFlagged = "Flagged";

        // Conversation.Status
        public const string ConversationActive = "Active";

        // SafetyFlag.Status
        public const string FlagOpen = "Open";
        public const string FlagResolved = "Resolved";
        public const string FlagDismissed = "Dismissed";

        // SafetyFlag.FlagType
        public const string FlagEmergency = "Emergency";
        public const string FlagDosageAdvice = "DosageAdvice";
        public const string FlagSpecialPopulation = "SpecialPopulation";
        public const string FlagDiagnosisRequest = "DiagnosisRequest";
        public const string FlagPrescriptionBypass = "PrescriptionBypass";
        public const string FlagDrugInteraction = "DrugInteraction";

        // SafetyFlag.Severity
        public const string SeverityLow = "Low";
        public const string SeverityMedium = "Medium";
        public const string SeverityHigh = "High";

        // KbDocument.ReviewStatus
        public const string KbDraft = "Draft";
        public const string KbApproved = "Approved";

        // InteractionRuleset.Status
        public const string RulesetApproved = "Approved";
        public const string RulesetDraft = "Draft";
    }
}
