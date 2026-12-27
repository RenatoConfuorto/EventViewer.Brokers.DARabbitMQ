using System;

namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Message name shown by the application: <c>&lt;Code&gt;:&lt;EventName&gt;</c>, or <c>&lt;Code&gt;</c> when the event
    /// name is unknown (design document §5).
    /// </summary>
    public static class MessageNameFormatter
    {
        public const char SEPARATOR = ':';

        public static string Format(string code, string eventName)
        {
            code = code ?? String.Empty;
            return String.IsNullOrEmpty(eventName) ? code : code + SEPARATOR + eventName;
        }

        /// <summary>
        /// Extracts the code (the part before the first ':') from a message name.
        /// </summary>
        /// <returns>False when the name is empty or has no code.</returns>
        public static bool TryParseCode(string messageName, out string code)
        {
            code = null;
            if (String.IsNullOrWhiteSpace(messageName))
                return false;

            int separator = messageName.IndexOf(SEPARATOR);
            string candidate = (separator < 0 ? messageName : messageName.Substring(0, separator)).Trim();
            if (candidate.Length == 0)
                return false;

            code = candidate;
            return true;
        }
    }
}
