using EventViewer.Contract.Logging;
using EventViewer.Contract.Models;

using Library_DARabbitMQ.Transport;

using System;

namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Turns a received message into the <see cref="MessageBuffer"/> of the application (design document §5).
    /// It never throws: whatever cannot be decoded becomes a <see cref="RawMessage"/>.
    /// </summary>
    internal sealed class MessageBufferFactory
    {
        private readonly PayloadCodec _codec;

        public MessageBufferFactory(PayloadCodec codec)
        {
            _codec = codec ?? throw new ArgumentNullException(nameof(codec));
        }

        public MessageBuffer Create(TransportMessage received, DefinitionCatalog catalog)
        {
            catalog = catalog ?? DefinitionCatalog.Empty;
            string code = received?.Code ?? String.Empty;
            string group = received?.Group ?? String.Empty;
            byte[] payload = received?.Payload ?? new byte[0];
            string eventName = null;
            object message;

            try
            {
                catalog.TryGetEventName(code, out eventName);

                if (catalog.TryGetType(code, out Type messageType))
                {
                    DecodeResult result = _codec.Decode(payload, messageType);
                    if (result.Success)
                    {
                        message = result.Message;
                    }
                    else
                    {
                        Logger_Manager.LogWarn($"Message <{code}> not decoded as {messageType.Name}: {result.Error}");
                        message = new RawMessage(code, group, eventName, result.Failure, payload);
                    }
                }
                else
                {
                    message = new RawMessage(code, group, eventName,
                        String.IsNullOrEmpty(eventName) ? RawMessageReason.NoDefinition : RawMessageReason.EventWithoutStruct,
                        payload);
                }
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
                message = new RawMessage(code, group, eventName, RawMessageReason.DecodeError, payload);
            }

            if (received != null)
            {
                Logger_Manager.LogDebug($"Received <{received.RoutingKey}>: Domain <{received.Domain}>, Area {received.AreaId}, "
                    + $"Station {received.StationCode}, TimeStamp {FormatTimeStamp(received.TimeStamp)}, {payload.Length} bytes");
            }

            return new MessageBuffer()
            {
                Header = new MessageHeader()
                {
                    ReceivedDate = DateTime.Now,
                    MessageName = MessageNameFormatter.Format(code, eventName),
                    MessageCode = short.TryParse(code, out short shortCode) ? shortCode : (short)0,
                    Source = received?.SourceId ?? String.Empty,
                    // Design document §5, P3: Host = Group, no IP address in the IMW7 header
                    Host = group,
                    IpAdd = String.Empty,
                },
                Message = message
            };
        }

        private static string FormatTimeStamp(double oaDate)
        {
            try
            {
                return oaDate == 0 ? "0" : DateTime.FromOADate(oaDate).ToString("yyyy-MM-dd HH:mm:ss.fff");
            }
            catch (ArgumentException)
            {
                return oaDate.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        }
    }
}
