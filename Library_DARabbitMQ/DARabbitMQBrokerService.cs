using DARabbitMQ.Common.Constants;

using EventViewer.Contract.Broker.Interfaces;
using EventViewer.Contract.Broker.Interfaces.Features;
using EventViewer.Contract.Helpers;
using EventViewer.Contract.Logging;
using EventViewer.Contract.Models;

using Library_DARabbitMQ.Protocol;
using Library_DARabbitMQ.Transport;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;

namespace Library_DARabbitMQ
{
    /// <summary>
    /// Broker service of the DARabbitMQ broker: it receives the whole traffic of a middleware domain through a single
    /// binding (<c>&lt;Domain&gt;.#</c>) and decodes the payloads with the definitions of the area (design document §3-5).
    /// No manual subscription and no file loading for the simulation (design document §2).
    /// </summary>
    public class DARabbitMQBrokerService : IBrokerService
        , IDictionaryDefinitions
        , ISimulator
        , IGrouping
        , IRecording
        , IMessageCompare
    {
        private static readonly TimeSpan CONNECT_TIMEOUT = TimeSpan.FromMilliseconds(DARabbitMQCnst.CONNECT_TIMEOUT_MS);

        private readonly Func<IMiddlewareTransport> _transportFactory;
        private readonly MessageBufferFactory _bufferFactory;
        private readonly OutgoingMessageFactory _outgoingFactory;
        private readonly object _sync = new object();
        // Serializes the publishing
        private readonly object _sendSync = new object();

        // Definition assemblies of an area: listed and registered through MessagesAssemblyHelper (tests replace them)
        private readonly Func<string, string[]> _listDefinitionFiles;
        private readonly Func<string, Assembly[]> _registerDefinitionAssemblies;

        private IMiddlewareTransport _transport;
        private DefinitionCatalog _catalog = DefinitionCatalog.Empty;
        private string _area;
        private volatile bool _isConnected;
        // True after a drop of the connection while connected, until it is restored
        private volatile bool _connectionLost;

        public bool IsConnected
        {
            get => _isConnected;
            private set => _isConnected = value;
        }

        public Assembly[] MessagesDefinitions { get; private set; }

        public event EventHandler<MessageBuffer> MessageReceived;
        public event EventHandler ConnectionDown;
        public event EventHandler ConnectionUp;

        /// <summary>
        /// Initializes the service, without connecting.
        /// </summary>
        public DARabbitMQBrokerService()
            : this(() => new DARabbitMQTransport())
        {
        }

        /// <summary>
        /// Initializes the service with another transport (tests).
        /// </summary>
        internal DARabbitMQBrokerService(Func<IMiddlewareTransport> transportFactory)
            : this(transportFactory, MessagesAssemblyHelper.GetMessagesAssemblies,
                MessagesAssemblyHelper.RegisterMessangesAssemblies)
        {
        }

        /// <summary>
        /// Initializes the service with another transport and other access to the definition assemblies (tests).
        /// </summary>
        internal DARabbitMQBrokerService(Func<IMiddlewareTransport> transportFactory,
            Func<string, string[]> listDefinitionFiles, Func<string, Assembly[]> registerDefinitionAssemblies)
        {
            _transportFactory = transportFactory ?? throw new ArgumentNullException(nameof(transportFactory));
            _listDefinitionFiles = listDefinitionFiles ?? throw new ArgumentNullException(nameof(listDefinitionFiles));
            _registerDefinitionAssemblies = registerDefinitionAssemblies ??
                                            throw new ArgumentNullException(nameof(registerDefinitionAssemblies));
            PayloadCodec codec = new PayloadCodec();
            _bufferFactory = new MessageBufferFactory(codec);
            _outgoingFactory = new OutgoingMessageFactory(codec);
        }

        /// <summary>
        /// Catalog of the loaded definitions.
        /// </summary>
        internal DefinitionCatalog Catalog => Volatile.Read(ref _catalog);

        /// <summary>
        /// Sets the current area used to resolve the message definitions.
        /// </summary>
        public void SetArea(string area)
            => _area = area;

        /// <summary>
        /// Loads and registers the definition assemblies of the current area and rebuilds the catalog.
        /// </summary>
        public void LoadAndRegisterDefinitionAssemblies()
        {
            // A new area has no assembly until its first import: the messages still arrive, as RawMessage.
            if (_listDefinitionFiles(_area).Length == 0)
            {
                MessagesDefinitions = new Assembly[0];
                Volatile.Write(ref _catalog, DefinitionCatalog.Empty);
                Logger_Manager.LogWarn($"DARabbitMQ: no message definitions for area <{_area}> yet: run Update definitions");
                return;
            }

            Assembly[] assemblies = _registerDefinitionAssemblies(_area);
            DefinitionCatalog catalog = DefinitionCatalog.Build(assemblies);
            MessagesDefinitions = assemblies;
            Volatile.Write(ref _catalog, catalog);
            Logger_Manager.LogInfo($"Message definitions of area <{_area}>: {assemblies.Length} assemblies, {catalog.CodeCount} codes, {catalog.Messages.Count} messages");
        }

        /// <summary>
        /// Connects to the RabbitMQ server and binds the receive queue to the domain (design document §4.4).
        /// </summary>
        /// <param name="connectionInfo">The connection information (<see cref="DARabbitMQConnectionInfo"/>).</param>
        /// <returns>False when the server is not reachable within the timeout or the domain is missing.</returns>
        public bool Connect(IConnectionInfo connectionInfo)
        {
            if (!(connectionInfo is DARabbitMQConnectionInfo info))
                throw new ArgumentException("Invalid connection info type. Expected DARabbitMQConnectionInfo.");

            if (String.IsNullOrWhiteSpace(info.Address))
            {
                Logger_Manager.LogError("DARabbitMQ: the address is required", true);
                return false;
            }
            if (String.IsNullOrWhiteSpace(info.Domain))
            {
                Logger_Manager.LogError("DARabbitMQ: the domain is required", true);
                return false;
            }

            CloseTransport();

            IMiddlewareTransport transport = _transportFactory();
            transport.ConnectionEstablished += OnTransportConnectionEstablished;
            transport.ConnectionLost += OnTransportConnectionLost;
            transport.MessageReceived += OnTransportMessageReceived;
            lock (_sync)
            {
                _transport = transport;
                _connectionLost = false;
            }

            if (!transport.Open(CreateSettings(info), CONNECT_TIMEOUT))
            {
                CloseTransport();
                return false;
            }

            IsConnected = true;
            Logger_Manager.LogInfo($"Connected to DARabbitMQ server <{info.Address}:{info.Port}>, domain <{info.Domain}>");
            return true;
        }

        private static TransportSettings CreateSettings(DARabbitMQConnectionInfo info)
            => new TransportSettings()
            {
                Host = info.Address.Trim(),
                Port = info.Port > 0 ? info.Port : DARabbitMQCnst.DEFAULT_PORT,
                Domain = info.Domain.Trim(),
                // Credentials are constants for now: DA applications use the RabbitMQ default (user decision, to be revisited)
                UserName = DARabbitMQCnst.DEFAULT_USER,
                Password = DARabbitMQCnst.DEFAULT_PASSWORD,
                VirtualHost = String.IsNullOrEmpty(info.VirtualHost) ? DARabbitMQCnst.DEFAULT_VHOST : info.VirtualHost,
                ExchangeName = String.IsNullOrEmpty(info.ExchangeName) ? DARabbitMQCnst.DEFAULT_EXCHANGE : info.ExchangeName,
                ServiceName = ServiceNameBuilder.Build(),
                QueueMaxLength = DARabbitMQCnst.DEFAULT_QUEUE_MAX_LENGTH,
                QueueExpiresMs = DARabbitMQCnst.DEFAULT_QUEUE_EXPIRES_MS,
                // The MEF plug-in DA.MW.Broker.Rabbit.Helper.dll is deployed next to the broker library
                DllLookupPath = Path.GetDirectoryName(typeof(DARabbitMQBrokerService).Assembly.Location),
            };

        /// <summary>
        /// Disconnects. No <see cref="ConnectionDown"/> is raised.
        /// </summary>
        public void Disconnect()
        {
            bool wasConnected = IsConnected;
            // Before closing: a drop caused by the closing is not reported
            IsConnected = false;
            try
            {
                CloseTransport();
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
            }
            if (wasConnected)
                Logger_Manager.LogInfo("Disconnected from DARabbitMQ server");
        }

        /// <summary>
        /// Closes the transport, if any: its events are no longer handled.
        /// </summary>
        private void CloseTransport()
        {
            IMiddlewareTransport transport;
            lock (_sync)
            {
                transport = _transport;
                _transport = null;
                _connectionLost = false;
            }
            if (transport == null)
                return;

            transport.ConnectionEstablished -= OnTransportConnectionEstablished;
            transport.ConnectionLost -= OnTransportConnectionLost;
            transport.MessageReceived -= OnTransportMessageReceived;
            transport.Close();
        }

        private bool IsCurrent(object sender)
            => sender != null && ReferenceEquals(sender, Volatile.Read(ref _transport));

        #region Send (design document §7)
        /// <summary>
        /// Sends a message (Manual Writer of the legacy application): same path as <see cref="Send(MessageBuffer)"/>.
        /// Never throws: the errors are logged.
        /// </summary>
        /// <param name="message">The message object (one of the types of the definitions, or a <see cref="RawMessage"/>).</param>
        /// <param name="messageId">The message name, as shown in the application (<c>&lt;Code&gt;:&lt;Name&gt;</c>), optional.</param>
        public void Send(object message, object messageId = null)
        {
            Send(new MessageBuffer()
            {
                Header = new MessageHeader() { MessageName = messageId as string },
                Message = message
            });
        }

        /// <summary>
        /// Sends a buffered message (Manual Writer, simulation, recordings). Code from the definitions (type) or from
        /// the message name, group from the host (<see cref="DARabbitMQCnst.DEFAULT_GROUP"/> when empty).
        /// Never throws: the errors are logged.
        /// </summary>
        public void Send(MessageBuffer message)
        {
            string name = message?.Header?.MessageName ?? message?.Message?.GetType().Name;
            try
            {
                IMiddlewareTransport transport = Volatile.Read(ref _transport);
                if (!IsConnected || transport == null)
                {
                    Logger_Manager.LogWarn($"DARabbitMQ: not connected, message <{name}> not sent");
                    return;
                }

                OutgoingMessage outgoing = _outgoingFactory.Create(message, Catalog);
                if (outgoing == null)
                    return;

                SendOutcome outcome;
                lock (_sendSync)
                {
                    outcome = transport.Publish(outgoing);
                }
                LogSendOutcome(outcome, name, outgoing);
            }
            catch (Exception ex)
            {
                Logger_Manager.LogError($"DARabbitMQ: message <{name}> not sent: {ex.GetType().Name}: {ex.Message}");
                Logger_Manager.LogException(ex);
            }
        }

        private static void LogSendOutcome(SendOutcome outcome, string name, OutgoingMessage outgoing)
        {
            string text = $"DARabbitMQ: message <{name}> (code <{outgoing.Code}>, group <{outgoing.Group}>, {outgoing.Payload?.Length ?? 0} bytes)";
            switch (outcome)
            {
                case SendOutcome.Sent:
                    Logger_Manager.LogDebug(text + " sent");
                    break;
                case SendOutcome.Queued:
                    Logger_Manager.LogInfo(text + " queued: sent when the connection is restored");
                    break;
                default:
                    Logger_Manager.LogWarn(text + $" not sent ({outcome})");
                    break;
            }
        }
        #endregion

        /// <summary>
        /// Received message: runs on the exclusive scheduler of the transport and never throws.
        /// </summary>
        private void OnTransportMessageReceived(object sender, TransportMessage received)
        {
            try
            {
                if (!IsCurrent(sender))
                    return;

                MessageBuffer buffer = _bufferFactory.Create(received, Catalog);
                MessageReceived?.Invoke(this, buffer);
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
            }
        }

        /// <summary>
        /// Disposes the service.
        /// </summary>
        public void Dispose()
        {
            try
            {
                Disconnect();
                Logger_Manager.LogDebug("DARabbitMQBrokerService disposed.");
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
            }
        }

        #region IDictionaryDefinitions
        /// <summary>
        /// Message type -> message name of the loaded definitions (the <c>MESSAGES_&lt;area&gt;</c> maps, see
        /// <see cref="GeneratedAssemblyCnst"/>).
        /// </summary>
        public Dictionary<Type, string> GetMessageDefinitions()
        {
            if (String.IsNullOrEmpty(_area))
                throw new InvalidOperationException("Area not set for DARabbitMQBrokerService.");
            return Catalog.Messages.ToDictionary(m => m.Key, m => m.Value);
        }
        #endregion

        #region Connection Up/Down
        private void OnTransportConnectionEstablished(object sender, EventArgs e)
        {
            try
            {
                if (!IsCurrent(sender) || !IsConnected || !_connectionLost)
                    return;

                _connectionLost = false;
                Logger_Manager.LogInfo("DARabbitMQ Connection UP");
                ConnectionUp?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
            }
        }

        private void OnTransportConnectionLost(object sender, EventArgs e)
        {
            try
            {
                if (!IsCurrent(sender) || !IsConnected)
                    return;

                _connectionLost = true;
                Logger_Manager.LogWarn("DARabbitMQ Connection DOWN", true);
                ConnectionDown?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
            }
        }
        #endregion
    }
}
