using DARabbitMQ.Common.Constants;

using EventViewer.Contract.Models;

using Library_DARabbitMQ.Transport;

using System;

namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Builds the message to publish from a message of the application (design document §7). Minimal version: the
    /// simulation send is completed by TASK-008.
    /// </summary>
    internal sealed class OutgoingMessageFactory
    {
        private readonly PayloadCodec _codec;

        public OutgoingMessageFactory(PayloadCodec codec)
        {
            _codec = codec ?? throw new ArgumentNullException(nameof(codec));
        }

        /// <summary>
        /// Message of a buffer or a recording: code from the message name (or from the type), group from the host.
        /// </summary>
        public OutgoingMessage Create(MessageBuffer buffer, DefinitionCatalog catalog)
        {
            if (buffer == null)
                throw new ArgumentNullException(nameof(buffer));
            // The code of a received message is the part of the message name before ':'
            MessageNameFormatter.TryParseCode(buffer.Header?.MessageName, out string code);
            return Build(buffer.Message, code, buffer.Header?.Host, catalog);
        }

        /// <summary>
        /// Message of the Manual Writer: the code comes from the type of the definitions.
        /// </summary>
        public OutgoingMessage Create(object message, string group, DefinitionCatalog catalog)
            => Build(message, null, group, catalog);

        private OutgoingMessage Build(object message, string code, string group, DefinitionCatalog catalog)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));
            catalog = catalog ?? DefinitionCatalog.Empty;

            byte[] payload;
            if (message is RawMessage raw)
            {
                if (String.IsNullOrEmpty(code))
                    code = raw.Code;
                payload = raw.GetPayloadBytes();
                if (String.IsNullOrEmpty(group))
                    group = raw.Group;
            }
            else
            {
                if (String.IsNullOrEmpty(code) && !catalog.TryGetCode(message.GetType(), out code))
                    throw new InvalidOperationException($"No code for the message type <{message.GetType().FullName}>");
                payload = _codec.Encode(message);
            }

            return new OutgoingMessage()
            {
                Code = code,
                Group = String.IsNullOrEmpty(group) ? DARabbitMQCnst.DEFAULT_GROUP : group,
                PlcId = String.Empty,
                Payload = payload
            };
        }
    }
}
