using System;
using System.ComponentModel;

namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Message that could not be decoded into a type of the definitions: the traffic stays visible
    /// (design document §5, P2).
    /// </summary>
    /// <remarks>
    /// Recordings are written with BinaryFormatter, which serializes the private fields by NAME: the names of the
    /// fields are frozen. Do not rename, remove or retype them.
    /// </remarks>
    [Serializable]
    public sealed class RawMessage
    {
        private readonly string _code;
        private readonly string _group;
        private readonly string _eventName;
        private readonly RawMessageReason _reason;
        private readonly byte[] _payload;

        public RawMessage(string code, string group, string eventName, RawMessageReason reason, byte[] payload)
        {
            _code = code ?? String.Empty;
            _group = group ?? String.Empty;
            _eventName = eventName ?? String.Empty;
            _reason = reason;
            _payload = payload == null ? new byte[0] : (byte[])payload.Clone();
        }

        /// <summary>
        /// Event code of the header.
        /// </summary>
        [Description("Event code of the header")]
        public string Code => _code;

        /// <summary>
        /// Group of the header.
        /// </summary>
        [Description("Group of the header")]
        public string Group => _group;

        /// <summary>
        /// Name of the event, empty when the code is unknown.
        /// </summary>
        [Description("Name of the event, empty when the code is unknown")]
        public string EventName => _eventName;

        /// <summary>
        /// Why the message was not decoded.
        /// </summary>
        [Description("Why the message was not decoded")]
        public RawMessageReason Reason => _reason;

        /// <summary>
        /// Length of the payload in bytes.
        /// </summary>
        [Description("Length of the payload in bytes")]
        public int PayloadLength => _payload?.Length ?? 0;

        /// <summary>
        /// Payload in hexadecimal.
        /// </summary>
        [Description("Payload in hexadecimal")]
        public string Payload => HexConverter.ToHex(_payload);

        /// <summary>
        /// Copy of the payload bytes.
        /// </summary>
        public byte[] GetPayloadBytes()
            => _payload == null ? new byte[0] : (byte[])_payload.Clone();

        public override string ToString()
            => $"{MessageNameFormatter.Format(_code, _eventName)} ({_reason}, {PayloadLength} bytes)";
    }
}
