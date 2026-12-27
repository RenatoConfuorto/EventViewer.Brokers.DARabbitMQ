using System.Collections.Generic;

namespace DARabbitMQ.Common.Definitions.Customizations
{
    /// <summary>
    /// Snapshot of the last import, used to compute row status (spec 6.8).
    /// </summary>
    public class ImportSnapshot
    {
        /// <summary>
        /// Events and structs of the last import.
        /// </summary>
        public List<SnapshotEntry> Entries { get; set; } = new List<SnapshotEntry>();
    }
}
