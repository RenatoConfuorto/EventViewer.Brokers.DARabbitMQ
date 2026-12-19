using System.Collections.Generic;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// A struct (or union/class, unsupported) as declared, before type resolution.
    /// </summary>
    internal sealed class ParsedStruct
    {
        /// <summary>
        /// Name of the struct: the typedef name for the typedef form, otherwise the tag.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Tag, null for an anonymous typedef struct.
        /// </summary>
        public string Tag { get; set; }

        /// <summary>
        /// struct, union or class.
        /// </summary>
        public string Keyword { get; set; }

        /// <summary>
        /// True for the typedef struct { ... } X; form.
        /// </summary>
        public bool IsTypedef { get; set; }

        /// <summary>
        /// Members in declaration order.
        /// </summary>
        public List<ParsedField> Fields { get; } = new List<ParsedField>();

        /// <summary>
        /// Construct outside v1 found in the body, null when none.
        /// </summary>
        public string UnsupportedProblem { get; set; }

        /// <summary>
        /// Body tokens joined, used to compare duplicate definitions.
        /// </summary>
        public string BodyText { get; set; }

        /// <summary>
        /// First token of the declaration (file, line, pragma pack).
        /// </summary>
        public Token Token { get; set; }
    }
}
