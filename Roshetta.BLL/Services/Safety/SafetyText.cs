using System.Text;

namespace Roshetta.BLL.Services.Safety
{
    /// <summary>Small text helpers shared by the screener, the retrieval step and the seeder (English + Arabic).</summary>
    internal static class SafetyText
    {
        private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
        {
            "the", "and", "for", "with", "can", "what", "how", "does", "this", "that", "are", "you", "your",
            "from", "have", "has", "when", "should", "would", "could", "take", "about", "there", "any", "not",
            "but", "its", "who", "why", "will", "may", "was", "were", "been", "into", "than", "then", "them",
            "على", "كيف", "ماذا", "هذا", "هذه", "ممكن", "اني", "انا", "انت", "عن", "مع", "هل", "ما"
        };

        public static bool ContainsArabic(string? text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (var ch in text)
            {
                if (ch >= '\u0600' && ch <= '\u06FF') return true;
            }
            return false;
        }

        /// <summary>Lower-cases and unifies Arabic letter variants so "الم" and "ألم" match.</summary>
        public static string Normalize(string? text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var sb = new StringBuilder(text.Length);
            foreach (var ch in text.ToLowerInvariant())
            {
                if ((ch >= '\u064B' && ch <= '\u0652') || ch == '\u0640') continue; // diacritics, tatweel
                sb.Append(ch switch
                {
                    'أ' or 'إ' or 'آ' => 'ا',
                    'ة' => 'ه',
                    'ى' => 'ي',
                    '’' => '\'',
                    _ => ch
                });
            }
            return sb.ToString();
        }

        /// <summary>All word tokens of the normalized text (no stop-word removal, no stemming).</summary>
        public static HashSet<string> RawTokens(string? text)
        {
            var tokens = new HashSet<string>(StringComparer.Ordinal);
            var sb = new StringBuilder();
            foreach (var ch in Normalize(text))
            {
                if (char.IsLetterOrDigit(ch))
                {
                    sb.Append(ch);
                }
                else if (sb.Length > 0)
                {
                    tokens.Add(sb.ToString());
                    sb.Clear();
                }
            }
            if (sb.Length > 0) tokens.Add(sb.ToString());
            return tokens;
        }

        /// <summary>Tokens used for knowledge-base retrieval: stop words removed, light stemming applied.</summary>
        public static HashSet<string> MeaningfulTokens(string? text)
        {
            var result = new HashSet<string>(StringComparer.Ordinal);
            foreach (var token in RawTokens(text))
            {
                if (token.Length < 3 || StopWords.Contains(token)) continue;
                result.Add(Stem(token));
            }
            return result;
        }

        private static string Stem(string token)
        {
            if (token.StartsWith("ال", StringComparison.Ordinal) && token.Length > 4) token = token.Substring(2);
            if (token.Length > 4 && token.EndsWith('s') && !token.EndsWith("ss", StringComparison.Ordinal))
                token = token.Substring(0, token.Length - 1);
            return token;
        }

        public static string Truncate(string? text, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var trimmed = text.Trim();
            if (trimmed.Length <= maxLength) return trimmed;
            var cut = trimmed.LastIndexOf(' ', maxLength - 1);
            if (cut < maxLength / 2) cut = maxLength - 1;
            return trimmed.Substring(0, cut).TrimEnd(' ', ',', ';', ':', '.', '،') + "…";
        }
    }

    /// <summary>Severity ordering shared by interaction severities (Minor..Contraindicated) and flag severities (Low..High).</summary>
    public static class SeverityRank
    {
        public static int Of(string? severity) => severity?.Trim().ToLowerInvariant() switch
        {
            "contraindicated" => 4,
            "major" => 3,
            "high" => 3,
            "moderate" => 2,
            "medium" => 2,
            "minor" => 1,
            "low" => 1,
            _ => 0
        };
    }
}
