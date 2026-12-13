
using System.Text;

namespace CsvThree
{
    public static class Util
    {
        // Characters that would break simple comma-delimited rows.
        private static bool IsBlockedChar(char c) => c is '"' or ',' or '\t' or '\r' or '\n';

        /// <summary>
        /// Strips quotes, commas, tabs, and line breaks so values stay single-line and delimiter-safe.
        /// </summary>
        public static string Clean(string? value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;

            var sb = new StringBuilder(value.Length);
            foreach (char c in value)
                if (!IsBlockedChar(c)) sb.Append(c);

            return sb.ToString().Trim();
        }
    }
}
