using System;
using System.Text;

namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Converts bytes to and from hexadecimal text ("0A 1B 2C").
    /// </summary>
    public static class HexConverter
    {
        private const string DIGITS = "0123456789ABCDEF";

        /// <summary>
        /// Bytes as uppercase hexadecimal pairs separated by a space; empty for null or no bytes.
        /// </summary>
        public static string ToHex(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
                return String.Empty;

            StringBuilder sb = new StringBuilder(bytes.Length * 3 - 1);
            for (int i = 0; i < bytes.Length; i++)
            {
                if (i > 0)
                    sb.Append(' ');
                sb.Append(DIGITS[bytes[i] >> 4]);
                sb.Append(DIGITS[bytes[i] & 0x0F]);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Parses hexadecimal text; spaces, '-' and ':' between the pairs are ignored.
        /// </summary>
        /// <exception cref="FormatException">Odd number of digits or a character that is not hexadecimal.</exception>
        public static byte[] FromHex(string text)
        {
            if (String.IsNullOrEmpty(text))
                return new byte[0];

            StringBuilder digits = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (c == ' ' || c == '-' || c == ':' || c == '\t' || c == '\r' || c == '\n')
                    continue;
                if (Value(c) < 0)
                    throw new FormatException($"Invalid hexadecimal character '{c}'");
                digits.Append(c);
            }
            if (digits.Length % 2 != 0)
                throw new FormatException("Odd number of hexadecimal digits");

            byte[] bytes = new byte[digits.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = (byte)((Value(digits[2 * i]) << 4) | Value(digits[2 * i + 1]));
            return bytes;
        }

        private static int Value(char c)
        {
            if (c >= '0' && c <= '9')
                return c - '0';
            if (c >= 'A' && c <= 'F')
                return c - 'A' + 10;
            if (c >= 'a' && c <= 'f')
                return c - 'a' + 10;
            return -1;
        }
    }
}
