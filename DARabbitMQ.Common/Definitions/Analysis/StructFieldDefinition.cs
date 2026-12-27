using System.Collections.Generic;

namespace DARabbitMQ.Common.Definitions.Analysis
{
    /// <summary>
    /// A field of a C struct (spec 6.2).
    /// </summary>
    public class StructFieldDefinition
    {
        /// <summary>
        /// Field name.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Primitive kind after resolving typedefs.
        /// </summary>
        public FieldPrimitiveKind Kind { get; set; }

        /// <summary>
        /// Type name as written in the source.
        /// </summary>
        public string TypeName { get; set; }

        /// <summary>
        /// Array dimensions (empty for scalars; the generator splits multi-dimensional arrays into one member per row, as DAMS).
        /// </summary>
        public List<int> Dimensions { get; set; } = new List<int>();

        /// <summary>
        /// Name of the nested struct when Kind is Struct.
        /// </summary>
        public string NestedStructName { get; set; }

        /// <summary>
        /// Comment of the field, emitted as [Description].
        /// </summary>
        public string Comment { get; set; }

        /// <summary>
        /// True for char arrays marshalled as strings.
        /// </summary>
        public bool IsCharString { get; set; }

        /// <summary>
        /// Offset in bytes for Pack 1, 2, 4, 8, 16.
        /// </summary>
        public Dictionary<int, int> OffsetByPack { get; set; } = new Dictionary<int, int>();
    }
}
