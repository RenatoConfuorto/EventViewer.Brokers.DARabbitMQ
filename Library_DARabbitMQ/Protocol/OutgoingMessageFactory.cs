using DARabbitMQ.Common.Constants;

using EventViewer.Contract.Logging;
using EventViewer.Contract.Models;

using Library_DARabbitMQ.Transport;

using System;

namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Builds the message to publish from a message of the application (design document §7): Manual Writer,
    /// simulation and recordings. SourceId and the other header fields are set by the transport.
    /// </summary>
    internal sealed class OutgoingMessageFactory
    {
        private readonly PayloadCodec _codec;

        public OutgoingMessageFactory(PayloadCodec codec)
        {
            _codec = codec ?? throw new ArgumentNullException(nameof(codec));
        }

        /// <summary>
        /// Message of a buffer: code from the catalog (type) or from the message name, group from the host.
        /// </summary>
        /// <returns>Null when the message cannot be sent (the reason is logged). Encoding errors are thrown.</returns>
        public OutgoingMessage Create(MessageBuffer buffer, DefinitionCatalog catalog)
        {
            if (buffer?.Message == null)
            {
                Logger_Manager.LogError($"Send: message <{buffer?.Header?.MessageName}> without content, not sent");
                return null;
            }
            catalog = catalog ?? DefinitionCatalog.Empty;
            string messageName = buffer.Header?.MessageName;
            string host = buffer.Header?.Host;

            if (buffer.Message is RawMessage raw)
                return CreateFromRaw(raw, host);

            string code = ResolveCode(buffer.Message.GetType(), messageName, catalog);
            if (String.IsNullOrEmpty(code))
            {
                Logger_Manager.LogError($"Send: no code for <{messageName}> (type <{buffer.Message.GetType().FullName}> not in the definitions, no '<Code>:' in the name), not sent");
                return null;
            }

            return new OutgoingMessage()
            {
                Code = code,
                Group = GroupOrDefault(host),
                PlcId = String.Empty,
                Payload = _codec.Encode(buffer.Message)
            };
        }

        /// <summary>
        /// Code of a decoded message: the map type → code of the catalog, otherwise the code prefix of the message name.
        /// </summary>
        // ATT-004 (Q2): pending user decision on which source wins when both exist and differ (e.g. a recording made
        // with older definitions). Current behaviour: the catalog map wins and a warning is logged.
        private static string ResolveCode(Type messageType, string messageName, DefinitionCatalog catalog)
        {
            bool fromCatalog = catalog.TryGetCode(messageType, out string catalogCode);
            // The Manual Writer names the message with the type name only: that is not a code
            bool fromName = MessageNameFormatter.TryParseCode(messageName, out string nameCode) && !IsTypeName(nameCode, messageType);

            if (fromCatalog)
            {
                if (fromName && nameCode != catalogCode)
                    Logger_Manager.LogWarn($"Send: message name <{messageName}> has code <{nameCode}>, the definitions map <{messageType.Name}> to <{catalogCode}>: <{catalogCode}> used");
                return catalogCode;
            }
            return fromName ? nameCode : null;
        }

        /// <summary>
        /// True when the name is the type name (Manual Writer), not a code.
        /// </summary>
        private static bool IsTypeName(string nameCode, Type messageType)
            => nameCode == messageType.Name || nameCode == messageType.FullName;

        /// <summary>
        /// Message not decoded (<see cref="RawMessage"/>).
        /// </summary>
        // ATT-004 (Q3): pending user decision on how a raw message is sent. Current behaviour (proposal): its original
        // payload bytes are re-published with its own code and group (the host of the buffer, then the default group,
        // when the raw message has no group).
        private static OutgoingMessage CreateFromRaw(RawMessage raw, string host)
        {
            if (String.IsNullOrEmpty(raw.Code))
            {
                Logger_Manager.LogError("Send: raw message without code, not sent");
                return null;
            }
            return new OutgoingMessage()
            {
                Code = raw.Code,
                Group = GroupOrDefault(String.IsNullOrEmpty(raw.Group) ? host : raw.Group),
                PlcId = String.Empty,
                Payload = raw.GetPayloadBytes()
            };
        }

        private static string GroupOrDefault(string group)
            => String.IsNullOrWhiteSpace(group) ? DARabbitMQCnst.DEFAULT_GROUP : group.Trim();
    }
}
