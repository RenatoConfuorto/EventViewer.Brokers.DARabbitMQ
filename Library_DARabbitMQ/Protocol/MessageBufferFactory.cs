using EventViewer.Contract.Logging;
using EventViewer.Contract.Models;

using Library_DARabbitMQ.Transport;

using System;
using System.Collections.Concurrent;

namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Turns a received message into the <see cref="MessageBuffer"/> of the application (design document §5).
    /// It never throws: whatever cannot be decoded becomes a <see cref="RawMessage"/>.
    /// </summary>
    internal sealed class MessageBufferFactory
    {
        private readonly PayloadCodec _codec;

        // (code, reason) pairs whose decoding failure was already reported at Warn level (once per session)
        private readonly ConcurrentDictionary<string, bool> _failureReported = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);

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
                    // PLC byte order (ATT-007): the RawMessage of a failure keeps the original bytes
                    DecodeResult result = _codec.Decode(payload, messageType, catalog.IsSwapped(code));
                    if (result.Success)
                    {
                        message = result.Message;
                    }
                    else
                    {
                        ReportDecodeFailure(code, messageType, result);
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

        /// <summary>
        /// Same policy as the length check of <see cref="PayloadCodec"/>: Warn the first time for each (code, reason)
        /// in the session, then Debug, so a flow of undecodable messages does not flood the log.
        /// </summary>
        private void ReportDecodeFailure(string code, Type messageType, DecodeResult result)
        {
            string text = $"Message <{code}> not decoded as {messageType.Name}: {result.Error}";
            if (_failureReported.TryAdd(code + "|" + result.Failure, true))
                Logger_Manager.LogWarn(text + " (further failures of this code and reason are logged at debug level)");
            else
                Logger_Manager.LogDebug(text);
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
