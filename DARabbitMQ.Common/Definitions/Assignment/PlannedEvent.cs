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

        /// <summary>
        /// True when the payload is in PLC byte order (ATT-007): the code is listed in SWAP_&lt;area&gt;.
        /// </summary>
        public bool Swap { get; set; }

        /// <summary>
        /// True when the type is generated as the L1L2 PLC buffer envelope (ATT-007); only with a struct.
        /// </summary>
        public bool PlcBuffer { get; set; }

        /// <summary>
        /// Number of items of the PLC buffer envelope (the #define _DIM value, 1 when absent).
        /// </summary>
        public int BufferCount { get; set; } = 1;
    }
}
