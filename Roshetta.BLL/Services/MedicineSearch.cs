using System.Text;

namespace Roshetta.BLL.Services
{
    /// <summary>
    /// Text matching for the medicine catalogue.
    ///
    /// The same medicine reaches us written several ways: "Panadol", "panadol 500", "بنادول",
    /// "بانادول", "أنتينال", "انتينال", and with Arabic-Indic digits ("٥٠٠") next to ASCII ones.
    /// A plain <c>Contains</c> on the raw column finds only one of those spellings, so both sides of
    /// every comparison are folded to one plain form first:
    ///  - case, punctuation, hyphens and repeated spaces are dropped,
    ///  - Arabic-Indic digits become ASCII digits,
    ///  - Arabic diacritics (tashkeel) and the tatweel are dropped,
    ///  - alef/hamza forms are unified to bare alef, alef maqsura to yaa, taa marbuta to haa.
    /// A second, looser form also drops the long vowels (ا و ي), because people write the same
    /// Arabic brand name with or without them ("بانادول" / "بنادول").
    /// </summary>
    public static class MedicineSearch
    {
        private const string ArabicLongVowels = "\u0627\u0648\u064A"; // ا و ي

        /// <summary>Folds a piece of text to the plain form both sides of a search are compared in.</summary>
        public static string Normalize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;

            var sb = new StringBuilder(value.Length);
            foreach (var raw in value.Normalize(NormalizationForm.FormKC))
            {
                // Arabic-Indic (٠-٩) and extended Arabic-Indic (۰-۹) digits.
                if (raw >= '\u0660' && raw <= '\u0669') { sb.Append((char)('0' + (raw - '\u0660'))); continue; }
                if (raw >= '\u06F0' && raw <= '\u06F9') { sb.Append((char)('0' + (raw - '\u06F0'))); continue; }

                switch (raw)
                {
                    // Harakat, tanween, shadda, sukun, superscript alef and the tatweel: decoration only.
                    case '\u064B': case '\u064C': case '\u064D': case '\u064E': case '\u064F':
                    case '\u0650': case '\u0651': case '\u0652': case '\u0653': case '\u0654':
                    case '\u0655': case '\u0670': case '\u0640':
                        continue;

                    case '\u0622': // آ
                    case '\u0623': // أ
                    case '\u0625': // إ
                    case '\u0671': // ٱ
                        sb.Append('\u0627'); // ا
                        continue;

                    case '\u0649': // ى
                        sb.Append('\u064A'); // ي
                        continue;

                    case '\u0629': // ة
                        sb.Append('\u0647'); // ه
                        continue;

                    case '\u0624': // ؤ
                        sb.Append('\u0648'); // و
                        continue;

                    case '\u0626': // ئ
                        sb.Append('\u064A'); // ي
                        continue;
                }

                // Everything that is not a letter or a digit separates words instead of being compared.
                sb.Append(char.IsLetterOrDigit(raw) ? char.ToLowerInvariant(raw) : ' ');
            }

            return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        /// <summary>The looser form: the same text without the Arabic long vowels ا و ي.</summary>
        public static string Skeleton(string? value)
        {
            var normalized = Normalize(value);
            var sb = new StringBuilder(normalized.Length);
            foreach (var ch in normalized)
            {
                if (ArabicLongVowels.IndexOf(ch) < 0) sb.Append(ch);
            }
            return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        /// <summary>The words of a search box, folded the same way as the text they are compared with.</summary>
        public static string[] Tokenize(string? term)
            => Normalize(term).Split(' ', StringSplitOptions.RemoveEmptyEntries);

        /// <summary>True when every word of the search appears in <paramref name="haystack"/>.</summary>
        public static bool Matches(string? haystack, string[] tokens)
        {
            if (tokens.Length == 0) return true;

            var text = Normalize(haystack);
            var looseText = Skeleton(text);

            foreach (var token in tokens)
            {
                if (text.Contains(token, StringComparison.Ordinal)) continue;

                // Short words are only compared strictly: a three-letter skeleton matches too much.
                var looseToken = Skeleton(token).Replace(" ", string.Empty);
                if (looseToken.Length >= 3 && looseText.Contains(looseToken, StringComparison.Ordinal)) continue;

                return false;
            }

            return true;
        }

        /// <summary>Joins the fields a medicine can be found by into one text to match against.</summary>
        public static string Haystack(params string?[] fields)
            => string.Join(' ', fields.Where(f => !string.IsNullOrWhiteSpace(f)));
    }
}
