namespace DARabbitMQ.Common.Definitions.Customizations
{
    /// <summary>
    /// Manual choices for one event; null properties are not overridden (spec 6.8).
    /// </summary>
    public class EventCustomization
    {
        /// <summary>
        /// #define name, or the C# type name for manual events.
        /// </summary>
        public string Key { get; set; }

        /// <summary>
        /// True for events created by hand.
        /// </summary>
        public bool IsManual { get; set; }

        /// <summary>
        /// Code (manual events only).
        /// </summary>
        public string Code { get; set; }

        /// <summary>
        /// Struct assigned by the user, null when not overridden.
        /// </summary>
        public string StructName { get; set; }

        /// <summary>
        /// True when the user explicitly assigned no struct.
        /// </summary>
        public bool StructIsNone { get; set; }

        /// <summary>
        /// Event name chosen by the user, null when not overridden.
        /// </summary>
        public string EventName { get; set; }

        /// <summary>
        /// Import flag set by the user, null when not overridden.
        /// </summary>
        public bool? Import { get; set; }

        /// <summary>
        /// PLC byte order flag set by the user, null when not overridden (default: see PlcDefaults, ATT-007).
        /// </summary>
        public bool? Swap { get; set; }

        /// <summary>
        /// PLC buffer envelope flag set by the user, null when not overridden (default: see PlcDefaults, ATT-007).
        /// </summary>
        public bool? PlcBuffer { get; set; }
    }
}
