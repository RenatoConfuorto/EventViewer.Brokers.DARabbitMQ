using System.Collections.Generic;
using DARabbitMQ.Common.Definitions.Analysis;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// A type after resolving typedefs, manual definitions and builtins.
    /// </summary>
    internal sealed class ResolvedType
    {
        /// <summary>
        /// Primitive kind (Struct for structs); null when unresolved.
        /// </summary>
        public FieldPrimitiveKind? Kind { get; set; }

        /// <summary>
        /// Name of the struct when Kind is Struct.
        /// </summary>
        public string StructName { get; set; }

        /// <summary>
        /// Array dimensions carried by typedefs, outermost first.
        /// </summary>
        public List<int> Dimensions { get; } = new List<int>();

        /// <summary>
        /// Keys of the missing definitions (see <see cref="MissingDefinitionCollector.KeyOf"/>).
        /// </summary>
        public HashSet<string> MissingKeys { get; } = new HashSet<string>();

        /// <summary>
        /// Construct outside v1, null when none.
        /// </summary>
        public string Problem { get; set; }
    }
}
