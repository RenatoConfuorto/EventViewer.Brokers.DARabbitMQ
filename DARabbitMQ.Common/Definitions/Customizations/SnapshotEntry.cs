namespace DARabbitMQ.Common.Definitions.Customizations
{
    /// <summary>
    /// An event or struct of the last import (spec 6.8).
    /// </summary>
    public class SnapshotEntry
    {
        /// <summary>
        /// Event or struct.
        /// </summary>
        public SnapshotEntryKind Kind { get; set; }

        /// <summary>
        /// #define name, manual type name or struct name.
        /// </summary>
        public string Key { get; set; }

        /// <summary>
        /// Event code (events only).
        /// </summary>
        public string Code { get; set; }

        /// <summary>
        /// Struct linked automatically (events only).
        /// </summary>
        public string AutoStructName { get; set; }

        /// <summary>
        /// Fingerprint of the struct fields.
        /// </summary>
        public string Fingerprint { get; set; }
    }
}
