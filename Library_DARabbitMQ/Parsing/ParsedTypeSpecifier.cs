using System.Collections.Generic;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// The type part of a declaration, e.g. "unsigned short", "struct PDI_T", "T_alpha".
    /// </summary>
    internal sealed class ParsedTypeSpecifier
    {
        /// <summary>
        /// Type words without qualifiers and without the struct/enum/union keyword.
        /// </summary>
        public List<string> Words { get; } = new List<string>();

        /// <summary>
        /// struct, enum, union or null.
        /// </summary>
        public string ElaboratedKeyword { get; set; }

        /// <summary>
        /// Type as written in the source (qualifiers excluded).
        /// </summary>
        public string Text { get; set; }

        /// <summary>
        /// First token of the specifier.
        /// </summary>
        public Token Token { get; set; }

        /// <summary>
        /// True when all the words are C type keywords.
        /// </summary>
        public bool IsKeywordType
        {
            get { return ElaboratedKeyword == null && Words.Count > 0 && Words.TrueForAll(BuiltinTypes.IsKeyword); }
        }
    }
}
