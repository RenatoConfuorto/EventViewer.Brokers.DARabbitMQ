using System.Collections.Generic;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// An enumerator.
    /// </summary>
    internal sealed class ParsedEnumMember
    {
        /// <summary>
        /// Enumerator name.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Explicit value expression, empty when implicit.
        /// </summary>
        public List<Token> ValueTokens { get; } = new List<Token>();

        /// <summary>
        /// Owning enum.
        /// </summary>
        public ParsedEnum Owner { get; set; }

        /// <summary>
        /// Index in the owning enum.
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        /// Token of the name.
        /// </summary>
        public Token Token { get; set; }
    }
}
