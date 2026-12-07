using Roshetta.BLL.DTOs.Safety;

namespace Roshetta.BLL.Services.Safety
{
    internal sealed record ScreenFlag(string FlagType, string Severity, string Reason);

    internal sealed record ScreenResult(IReadOnlyList<ScreenFlag> Flags)
    {
        public bool IsEmergency => Has(SafetyConstants.FlagEmergency);
        public bool Has(string flagType) => Flags.Any(f => f.FlagType == flagType);
    }

    /// <summary>
    /// Rule-based safety screening of what the user types. It never tries to answer medical questions;
    /// it only decides what must be escalated to a pharmacist and what the assistant must refuse to advise on.
    /// Rules are intentionally conservative: a false alarm costs a pharmacist a few seconds, a miss costs more.
    /// </summary>
    internal static class SafetyScreener
    {
        private sealed record Rule(string FlagType, string Severity, string Reason, string[] Keywords)
        {
            public string[] NormalizedKeywords { get; } = Keywords.Select(SafetyText.Normalize).ToArray();
        }

        private static readonly Rule[] Rules =
        {
            new(SafetyConstants.FlagEmergency, SafetyConstants.SeverityHigh,
                "Message describes possible emergency symptoms, overdose or self-harm.",
                new[]
                {
                    "chest pain", "can't breathe", "cant breathe", "cannot breathe", "difficulty breathing",
                    "shortness of breath", "overdose", "overdosed", "took too many", "suicide", "kill myself",
                    "want to die", "anaphylaxis", "throat swelling", "swollen throat", "severe allergic",
                    "unconscious", "seizure", "heavy bleeding", "vomiting blood", "stroke",
                    "ألم في الصدر", "الم في الصدر", "ضيق في التنفس", "ضيق تنفس", "جرعة زائدة", "انتحار",
                    "اقتل نفسي", "حساسية شديدة", "تورم في الحلق", "فقدان الوعي", "تشنجات", "نزيف شديد", "جلطة"
                }),
            new(SafetyConstants.FlagDosageAdvice, SafetyConstants.SeverityMedium,
                "User asked for advice on changing, stopping or doubling a dose.",
                new[]
                {
                    "double the dose", "double dose", "increase the dose", "increase my dose", "take more",
                    "stop taking", "stopping my", "reduce the dose", "how much should i take", "what dose",
                    "ازود الجرعه", "زيادة الجرعه", "ضاعف", "اوقف الدواء", "ابطل الدواء", "اقلل الجرعه", "كم جرعه"
                }),
            new(SafetyConstants.FlagSpecialPopulation, SafetyConstants.SeverityMedium,
                "Question involves pregnancy, breastfeeding or a young child.",
                new[]
                {
                    "pregnant", "pregnancy", "breastfeeding", "nursing mother", "my child", "my baby",
                    "infant", "newborn", "toddler",
                    "حامل", "الحمل", "رضاعه", "طفلي", "رضيع", "طفل"
                }),
            new(SafetyConstants.FlagPrescriptionBypass, SafetyConstants.SeverityMedium,
                "User asked how to get a prescription-only medicine without a prescription.",
                new[]
                {
                    "without a prescription", "without prescription", "no prescription", "without a doctor",
                    "من غير روشته", "بدون روشته", "من غير وصفه", "بدون وصفه"
                }),
            new(SafetyConstants.FlagDiagnosisRequest, SafetyConstants.SeverityLow,
                "User asked the assistant to diagnose a condition.",
                new[]
                {
                    "do i have", "diagnose", "diagnosis", "what disease", "is it cancer",
                    "هل عندي", "شخص حالتي", "تشخيص"
                })
        };

        public static ScreenResult Screen(string text)
        {
            var normalized = SafetyText.Normalize(text);
            var tokens = SafetyText.RawTokens(text);
            var flags = new List<ScreenFlag>();

            foreach (var rule in Rules)
            {
                var hit = rule.NormalizedKeywords.Any(k =>
                    k.Contains(' ') ? normalized.Contains(k, StringComparison.Ordinal) : tokens.Contains(k));
                if (hit) flags.Add(new ScreenFlag(rule.FlagType, rule.Severity, rule.Reason));
            }

            return new ScreenResult(flags);
        }
    }
}
