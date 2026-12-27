using System;

namespace Library_DARabbitMQ.Transport
{
    /// <summary>
    /// Message received from the middleware: the fields of the IMW7 header and the payload (without the header).
    /// </summary>
    internal sealed class TransportMessage : EventArgs
    {
        public string Domain { get; set; }
        public string Group { get; set; }

        /// <summary>
        /// Event code, as a string (e.g. "2150").
        /// </summary>
        public string Code { get; set; }
        public string SourceId { get; set; }
        public string PlcId { get; set; }
        public string RoutingKey { get; set; }
        public int AreaId { get; set; }
        public int StationCode { get; set; }

        /// <summary>
        /// OADate, local time of the sender.
        /// </summary>
        public double TimeStamp { get; set; }

        /// <summary>
        /// Payload, never null.
        /// </summary>
        public byte[] Payload { get; set; }
    }
}
