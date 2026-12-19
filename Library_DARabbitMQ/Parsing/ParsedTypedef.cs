using System.Collections.Generic;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// A typedef to a non-struct type, e.g. typedef char T_alpha[sizeof(ALPHA)];
    /// </summary>
    internal sealed class ParsedTypedef
    {
        /// <summary>
        /// New type name.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Aliased type.
        /// </summary>
        public ParsedTypeSpecifier Type { get; set; }

        /// <summary>
        /// Array dimension expressions, outermost first.
        /// </summary>
        public List<List<Token>> Dimensions { get; } = new List<List<Token>>();

        /// <summary>
        /// Construct outside v1 (pointer, function pointer), null when none.
        /// </summary>
        public string UnsupportedProblem { get; set; }

        /// <summary>
        /// Token of the new name.
        /// </summary>
        public Token Token { get; set; }
    }
}
