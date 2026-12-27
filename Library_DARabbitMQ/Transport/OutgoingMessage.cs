namespace Library_DARabbitMQ.Transport
{
    /// <summary>
    /// Message to publish: the other header fields (Domain, SourceId, AreaId, StationCode, TimeStamp) are set by the transport.
    /// </summary>
    internal sealed class OutgoingMessage
    {
        public string Code { get; set; }
        public string Group { get; set; }
        public string PlcId { get; set; }
        public byte[] Payload { get; set; }
    }
}
