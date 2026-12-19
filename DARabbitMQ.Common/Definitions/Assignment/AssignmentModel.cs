using System.Collections.Generic;

namespace DARabbitMQ.Common.Definitions.Assignment
{
    /// <summary>
    /// Content of the "Event assignment" popup (spec 6.7).
    /// </summary>
    public class AssignmentModel
    {
        /// <summary>
        /// Event rows.
        /// </summary>
        public List<EventRow> Events { get; set; } = new List<EventRow>();

        /// <summary>
        /// Structs without an event.
        /// </summary>
        public List<UnassignedStructRow> UnassignedStructs { get; set; } = new List<UnassignedStructRow>();

        /// <summary>
        /// Pack used for the sizes shown.
        /// </summary>
        public int Pack { get; set; } = 8;
    }
}
