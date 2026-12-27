using System.Collections.Generic;

namespace DARabbitMQ.Common.Definitions.Analysis
{
    /// <summary>
    /// A row of the "Missing definitions" popup (spec 6.6).
    /// </summary>
    public class MissingDefinition
    {
        /// <summary>
        /// Kind of missing element.
        /// </summary>
        public MissingDefinitionKind Kind { get; set; }

        /// <summary>
        /// Name of the missing element (e.g. ALPHA).
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// File where it is used.
        /// </summary>
        public string File { get; set; }

        /// <summary>
        /// Line where it is used.
        /// </summary>
        public int Line { get; set; }

        /// <summary>
        /// Struct where it is used, if any.
        /// </summary>
        public string StructName { get; set; }

        /// <summary>
        /// Events that cannot be generated because of it.
        /// </summary>
        public List<string> AffectedEvents { get; set; } = new List<string>();

        /// <summary>
        /// True when it does not prevent any generation.
        /// </summary>
        public bool IsInformational { get; set; }

        /// <summary>
        /// Additional explanation of the row, if any (e.g. for a duplicate struct: where the kept definition is and
        /// whether the definitions are identical or different).
        /// </summary>
        public string Details { get; set; }
    }
}
