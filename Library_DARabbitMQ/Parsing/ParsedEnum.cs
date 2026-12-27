using System.Collections.Generic;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// An enum declaration (stored as a 4-byte int).
    /// </summary>
    internal sealed class ParsedEnum
    {
        /// <summary>
        /// Tag or typedef name, null when anonymous.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Enumerators in order.
        /// </summary>
        public List<ParsedEnumMember> Members { get; } = new List<ParsedEnumMember>();

        /// <summary>
        /// First token of the declaration.
        /// </summary>
        public Token Token { get; set; }
    }
}
