using System.Collections.Generic;

namespace DARabbitMQ.Common.Definitions.Analysis
{
    /// <summary>
    /// A C struct found in the sources (spec 6.2).
    /// </summary>
    public class StructDefinition
    {
        /// <summary>
        /// Struct name (tag or typedef name).
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// File where the struct is declared.
        /// </summary>
        public string File { get; set; }

        /// <summary>
        /// Line of the declaration.
        /// </summary>
        public int Line { get; set; }

        /// <summary>
        /// Fields in declaration order.
        /// </summary>
        public List<StructFieldDefinition> Fields { get; set; } = new List<StructFieldDefinition>();

        /// <summary>
        /// #pragma pack in effect at the declaration, if any (it overrides the area Pack).
        /// </summary>
        public int? PragmaPack { get; set; }

        /// <summary>
        /// Size in bytes for Pack 1, 2, 4, 8, 16.
        /// </summary>
        public Dictionary<int, int> SizeByPack { get; set; } = new Dictionary<int, int>();

        /// <summary>
        /// Alignment in bytes for Pack 1, 2, 4, 8, 16.
        /// </summary>
        public Dictionary<int, int> AlignByPack { get; set; } = new Dictionary<int, int>();

        /// <summary>
        /// Hash of the field layout, used by the import snapshot (spec 6.8).
        /// </summary>
        public string Fingerprint { get; set; }

        /// <summary>
        /// False when a type or constant used by the struct is missing (spec 6.6).
        /// </summary>
        public bool IsComplete { get; set; }

        /// <summary>
        /// True when the struct uses unions, bit fields or other constructs outside v1.
        /// </summary>
        public bool IsUnsupported { get; set; }

        /// <summary>
        /// Description of the missing or unsupported element.
        /// </summary>
        public string Problem { get; set; }

        /// <summary>
        /// True for the typedef struct { ... } X; form.
        /// </summary>
        public bool IsTypedef { get; set; }

        /// <summary>
        /// True when another struct contains this one as a field (spec 6.7).
        /// </summary>
        public bool IsUsedAsField { get; set; }
    }
}
