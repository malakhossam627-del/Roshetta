using System.Text;
using System.Text.RegularExpressions;

namespace Roshetta.BLL.Services.Safety
{
    /// <summary>Splits a knowledge-base document into paragraph-sized chunks that the assistant can cite.</summary>
    public static class KbChunker
    {
        public static List<string> Split(string? content, int maxLength = 700)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(content)) return result;

            var normalized = content.Replace("\r\n", "\n").Replace('\r', '\n');
            var paragraphs = Regex.Split(normalized, @"\n\s*\n")
                .Select(p => p.Trim())
                .Where(p => p.Length > 0);

            var current = new StringBuilder();
            foreach (var paragraph in paragraphs)
            {
                foreach (var piece in BreakLong(paragraph, maxLength))
                {
                    if (current.Length > 0 && current.Length + piece.Length + 2 > maxLength)
                    {
                        result.Add(current.ToString());
                        current.Clear();
                    }
                    if (current.Length > 0) current.Append("\n\n");
                    current.Append(piece);
                }
            }
            if (current.Length > 0) result.Add(current.ToString());
            return result;
        }

        private static IEnumerable<string> BreakLong(string paragraph, int maxLength)
        {
            if (paragraph.Length <= maxLength)
            {
                yield return paragraph;
                yield break;
            }

            var sb = new StringBuilder();
            foreach (var word in paragraph.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (sb.Length > 0 && sb.Length + word.Length + 1 > maxLength)
                {
                    yield return sb.ToString();
                    sb.Clear();
                }
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(word);
            }
            if (sb.Length > 0) yield return sb.ToString();
        }
    }
}
