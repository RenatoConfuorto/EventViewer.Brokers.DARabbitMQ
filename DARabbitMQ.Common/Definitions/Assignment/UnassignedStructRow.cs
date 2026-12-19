using System.Collections.Generic;

namespace DARabbitMQ.Common.Definitions.Assignment
{
    /// <summary>
    /// A struct not assigned to any event (spec 6.7).
    /// </summary>
    public class UnassignedStructRow
    {
        /// <summary>
        /// Struct name.
        /// </summary>
        public string StructName { get; set; }

        /// <summary>
        /// Size in bytes for each Pack.
        /// </summary>
        public Dictionary<int, int> SizeByPack { get; set; } = new Dictionary<int, int>();

        /// <summary>
        /// True when the user ignores the struct.
        /// </summary>
        public bool Ignored { get; set; }

        /// <summary>
        /// True when the struct was not in the last import.
        /// </summary>
        public bool IsNew { get; set; }
    }
}
