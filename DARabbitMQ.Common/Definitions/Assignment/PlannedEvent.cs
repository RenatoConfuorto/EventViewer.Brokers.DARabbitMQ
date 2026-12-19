namespace DARabbitMQ.Common.Definitions.Assignment
{
    /// <summary>
    /// An event to generate (spec 6.4, 6.7 Names).
    /// </summary>
    public class PlannedEvent
    {
        /// <summary>
        /// Event code.
        /// </summary>
        public string Code { get; set; }

        /// <summary>
        /// Name written in MESSAGES_&lt;area&gt;.
        /// </summary>
        public string EventName { get; set; }

        /// <summary>
        /// C# type name.
        /// </summary>
        public string TypeName { get; set; }

        /// <summary>
        /// Struct providing the fields, null for RawMessage.
        /// </summary>
        public string StructName { get; set; }

        /// <summary>
        /// #define name, null for manual events.
        /// </summary>
        public string DefineName { get; set; }
    }
}
