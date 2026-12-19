using System.Collections.Generic;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// A struct member as declared, before type resolution.
    /// </summary>
    internal sealed class ParsedField
    {
        /// <summary>
        /// Member name.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Declared type.
        /// </summary>
        public ParsedTypeSpecifier Type { get; set; }

        /// <summary>
        /// Array dimension expressions, outermost first.
        /// </summary>
        public List<List<Token>> Dimensions { get; } = new List<List<Token>>();

        /// <summary>
        /// Trailing comment of the line of the member name.
        /// </summary>
        public string Comment { get; set; }

        /// <summary>
        /// Token of the member name.
        /// </summary>
        public Token NameToken { get; set; }
    }
}
