using System.Globalization;

namespace DARabbitMQ.Common.Definitions.Merge
{
    /// <summary>
    /// Comparison and validation of event codes, kept as decimal strings in the model.
    /// </summary>
    public static class EventCodeHelper
    {
        /// <summary>
        /// True when the code is a non-negative decimal integer.
        /// </summary>
        public static bool IsValid(string code)
        {
            long value;
            return TryParse(code, out value);
        }

        /// <summary>
        /// Parses a code (decimal, surrounding blanks allowed).
        /// </summary>
        public static bool TryParse(string code, out long value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(code))
                return false;
            return long.TryParse(code.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>
        /// Canonical form of a code: the decimal value without leading zeros, or the trimmed text when not valid.
        /// </summary>
        public static string Normalize(string code)
        {
            long value;
            if (TryParse(code, out value))
                return value.ToString(CultureInfo.InvariantCulture);
            return code == null ? string.Empty : code.Trim();
        }

        /// <summary>
        /// True when two codes denote the same value.
        /// </summary>
        public static bool AreEqual(string a, string b)
        {
            return string.Equals(Normalize(a), Normalize(b), System.StringComparison.Ordinal);
        }
    }
}
