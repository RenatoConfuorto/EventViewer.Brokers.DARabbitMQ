namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Why a message is delivered as <see cref="RawMessage"/> (design document §5, P2).
    /// The values are stored in the recordings: do not renumber them.
    /// </summary>
    public enum RawMessageReason
    {
        /// <summary>
        /// No definition for the code (watchdog, codes of other areas).
        /// </summary>
        NoDefinition = 0,

        /// <summary>
        /// The event is defined but has no struct.
        /// </summary>
        EventWithoutStruct = 1,

        /// <summary>
        /// The payload could not be decoded with the struct of the code.
        /// </summary>
        DecodeError = 2,

        /// <summary>
        /// The payload length differs from the size of the struct.
        /// </summary>
        LengthMismatch = 3
    }
}
