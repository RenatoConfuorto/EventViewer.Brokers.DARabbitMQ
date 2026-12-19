using EventViewer.Contract.Broker;
using EventViewer.Contract.Broker.Interfaces;
using EventViewer.Contract.Broker.Interfaces.Features;
using EventViewer.Contract.Constants;
using EventViewer.Contract.Helpers;
using EventViewer.Contract.Logging;
using EventViewer.Contract.Models;

using DARabbitMQ.Common.Constants;

using Library_DARabbitMQ.Transport;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Library_DARabbitMQ
{
    /// <summary>
    /// Broker service of the DARabbitMQ broker: the starting point of a new broker.
    /// It already implements the whole set of optional features (messages configuration popup, message
    /// definitions, simulation messages loading, simulation, grouping, recording, compare) and the
    /// connection / subscription flow. Everything that depends on the real transport is marked with
    /// <c>TODO</c>: connect, subscribe, send and the reception callback.
    /// Remove the interfaces of the features the broker does not offer.
    /// </summary>
    public class DARabbitMQBrokerService : IBrokerService
        , IMessageConfigurationService
        , IDictionaryDefinitions
        , ISimulationMessagesLoader
        , ISimulator
        , IGrouping
        , IRecording
        , IMessageCompare
    {
        /// <summary>
        /// Time <see cref="Connect"/> waits for the first connection (design document §4.4, P7).
        /// </summary>
        private static readonly TimeSpan CONNECT_TIMEOUT = TimeSpan.FromSeconds(10);

        private DARabbitMQTransport _transport;

        private string _area;

        /// <summary>
        /// Message type -> message name, built from the definitions of the area when connecting.
        /// </summary>
        private static Dictionary<Type, string> messagesList = new Dictionary<Type, string>();

        public List<IMessageConfiguration> SubscribedMessages { get; private set; } = new List<IMessageConfiguration>();

        public bool IsConnected { get; private set; }
        public Assembly[] MessagesDefinitions { get; private set; }

        public event EventHandler<MessageBuffer> MessageReceived;
        public event EventHandler ConnectionDown;
        public event EventHandler ConnectionUp;

        /// <summary>
        /// Initializes the service. Create the client of the transport here, without connecting it.
        /// </summary>
        public DARabbitMQBrokerService()
        {
            // TODO: create the client and register OnConnectionUp / OnConnectionDown on it.
        }

        /// <summary>
        /// Sets the current area used to resolve message definitions/configuration.
        /// </summary>
        public void SetArea(string area)
            => _area = area;

        /// <summary>
        /// Loads and registers definition assemblies for the current area.
        /// </summary>
        public void LoadAndRegisterDefinitionAssemblies()
            => MessagesDefinitions = MessagesAssemblyHelper.RegisterMessangesAssemblies(_area);

        /// <summary>
        /// Connects to the server and subscribes to the configured messages.
        /// </summary>
        /// <param name="connectionInfo">The connection information (<see cref="DARabbitMQConnectionInfo"/>).</param>
        public bool Connect(IConnectionInfo connectionInfo)
        {
            if (!(connectionInfo is DARabbitMQConnectionInfo dARabbitMQConnectionInfo))
                throw new ArgumentException("Invalid connection info type. Expected DARabbitMQConnectionInfo.");

            CloseTransport();
            _transport = new DARabbitMQTransport();
            _transport.ConnectionLost += (s, e) => OnConnectionDown();
            _transport.ConnectionRestored += (s, e) => OnConnectionUp();
            if (!_transport.Connect(dARabbitMQConnectionInfo.Address, DARabbitMQTransport.DEFAULT_PORT, CONNECT_TIMEOUT))
            {
                CloseTransport();
                return false;
            }

            // Connecting is the only flow that stores the configuration chosen by the user.
            List<IMessageConfiguration> messages = OpenConfigurationPopup(true);

            messagesList = GetMessageDefinitions();
            if (messages != null)
            {
                SubscribedMessages = messages;

                Logger_Manager.LogInfo($"Connected to DARabbitMQ server. Address: <{dARabbitMQConnectionInfo.Address}>");

                SubscribeMessages(SubscribedMessages.Where(m => m.IsEnabled).ToList());
                IsConnected = true;
            }
            else
            {
                CloseTransport();
            }
            return IsConnected;
        }

        /// <summary>
        /// Disconnects and unsubscribes from all messages.
        /// </summary>
        public void Disconnect()
        {
            try
            {
                // Unsubscribe all before disconnecting
                UnsubscribeAll();
                IsConnected = false;
                CloseTransport();
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
            }
            IsConnected = false;
            Logger_Manager.LogInfo("Disconnected from DARabbitMQ server");
        }

        /// <summary>
        /// Closes the transport client, if any. A drop caused by the closing is not reported.
        /// </summary>
        private void CloseTransport()
        {
            DARabbitMQTransport transport = _transport;
            _transport = null;
            transport?.Dispose();
        }

        /// <summary>
        /// Sends a message.
        /// </summary>
        /// <param name="message">The message object (one of the types of the definitions).</param>
        /// <param name="messageId">The message name, as shown in the application.</param>
        public void Send(object message, object messageId = null)
        {
            // TODO: send the message through the client.
            throw new NotImplementedException("DARabbitMQBrokerService.Send is not implemented.");
        }

        /// <summary>
        /// Sends a buffered message using the message name as identifier.
        /// </summary>
        public void Send(MessageBuffer message)
            => this.Send(message.Message, message.Header.MessageName);

        // IMessageConfigurationService
        /// <summary>
        /// Opens the messages configuration view hosted by the views module.
        /// </summary>
        /// <param name="saveConfiguration">True to also store the configuration when confirmed.</param>
        /// <param name="currentConfiguration">
        /// Configuration to show; when null the view shows the stored one.
        /// </param>
        /// <returns>The configuration chosen by the user, or null when cancelled.</returns>
        private List<IMessageConfiguration> OpenConfigurationPopup(bool saveConfiguration, IEnumerable<IMessageConfiguration> currentConfiguration = null)
        {
            Dictionary<string, object> parameters = new Dictionary<string, object>()
            {
                { DARabbitMQPopupCnst.AREA_PARAM, _area },
                { DARabbitMQPopupCnst.SAVE_CONFIGURATION_PARAM, saveConfiguration }
            };

            if (currentConfiguration != null)
                parameters.Add(DARabbitMQPopupCnst.MESSAGES_PARAM, currentConfiguration);

            return ViewHelper.OpenPopupDialog(DARabbitMQViewNames.MessagesConfigurationView, parameters)
                as List<IMessageConfiguration>;
        }

        /// <summary>
        /// Updates message subscription configuration at runtime, without changing the stored one.
        /// </summary>
        public void UpdateConfiguration()
        {
            var messagesConf = OpenConfigurationPopup(false, SubscribedMessages);
            if (messagesConf == null)
                return;
            foreach (var m in messagesConf)
            {
                var existing = SubscribedMessages.FirstOrDefault(x => x.MessageType == m.MessageType);
                if (existing == null)
                {
                    if (m.IsEnabled && SubscribedMessages.Count <= DARabbitMQCnst.MAX_SUBSCRIBES)
                    {
                        Subscribe(m.MessageName, m.MessageType);
                        SubscribedMessages.Add(m);
                        Logger_Manager.LogInfo($"Subscribed to message <{m.MessageName}>, type <{m.MessageType.Name}>");
                    }
                }
                else if (!m.IsEnabled)
                {
                    Unsubscribe(m.MessageName);
                    SubscribedMessages.Remove(existing);
                    Logger_Manager.LogInfo($"Unsubscribed from message <{m.MessageName}>, type <{m.MessageType.Name}>");
                }
            }
        }

        private void Subscribe(string messageName, Type messageType)
        {
            // TODO: subscribe to the message on the client; its callback must call OnTransportMessageReceived.
        }

        private void SubscribeMessages(List<IMessageConfiguration> messages)
        {
            SubscribedMessages = messages.ToList();
            int cnt = DARabbitMQCnst.RESERVED_SUBSCRIBES;
            int skipped = 0;

            foreach (var m in messages)
            {
                if (cnt >= DARabbitMQCnst.MAX_SUBSCRIBES)
                {
                    Logger_Manager.LogWarn($"Max limit reached. Skipping <{m.MessageName}>");
                    skipped++;
                    continue;
                }

                Subscribe(m.MessageName, m.MessageType);
                Logger_Manager.LogInfo($"Subscribed to <{m.MessageName}>");
                cnt++;
            }
            Logger_Manager.LogInfo($"Subscribed to {cnt} messages");
            if (skipped > 0)
                Logger_Manager.LogWarn($"Skipped {skipped} messages due to max limit", true);
        }

        private void Unsubscribe(string messageName)
        {
            // TODO: unsubscribe from the message on the client.
        }

        private void UnsubscribeAll()
        {
            foreach (var s in SubscribedMessages.ToList())
                Unsubscribe(s.MessageName);
        }

        /// <summary>
        /// To be called by the transport when a message arrives: wraps it in a <see cref="MessageBuffer"/>
        /// and raises <see cref="MessageReceived"/>. Fill the header with what the transport knows about
        /// the sender (empty strings when it knows nothing: filters read these fields).
        /// </summary>
        private void OnTransportMessageReceived(object message)
        {
            MessageHeader header = new MessageHeader()
            {
                ReceivedDate = DateTime.Now,
                Host = String.Empty,
                IpAdd = String.Empty,
                Source = String.Empty,
                MessageName = GetMessageName(message.GetType()),
            };
            MessageBuffer messageBuffer = new MessageBuffer()
            {
                Header = header,
                Message = message
            };
            this.MessageReceived?.Invoke(this, messageBuffer);
        }

        public static string GetMessageName(Type messageType)
        {
            if (messagesList.TryGetValue(messageType, out var message))
                return message;

            return String.Empty;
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
        /// Message type -> message name of the current area. The definitions are read from the
        /// <c>ComDefs_&lt;area&gt;</c> class of the definition assembly, which must expose a static
        /// <c>MESSAGES_&lt;area&gt;</c> dictionary: this is the convention the updater
        /// (<see cref="DARabbitMQMessageDefinitionsUpdater"/>) has to follow when it generates the assembly.
        /// </summary>
        public Dictionary<Type, string> GetMessageDefinitions()
        {
            if (String.IsNullOrEmpty(_area))
                throw new InvalidOperationException("Area not set for DARabbitMQBrokerService.");
            if (MessagesDefinitions == null || MessagesDefinitions.Length == 0)
                return new Dictionary<Type, string>();
            return (Dictionary<Type, string>)
                MessagesDefinitions[0]
                .GetTypes().Where(t => t.Name == $"ComDefs_{_area}").FirstOrDefault()
                    .GetField($"MESSAGES_{_area}").GetValue(null);
        }

        #endregion

        #region ISimulationMessagesLoader
        public IEnumerable<MessageBuffer> LoadSimulationMessages(string area)
        {
            Dictionary<string, object> parameters = new Dictionary<string, object>()
            {
                { DARabbitMQPopupCnst.AREA_PARAM, area }
            };

            return ViewHelper.OpenPopupDialog(DARabbitMQViewNames.LoadMessagesView, parameters)
                as List<MessageBuffer>;
        }
        public IEnumerable<MessageBuffer> LoadSimulationMessages()
            => LoadSimulationMessages(this._area);
        #endregion

        #region Connection Up/Down
        /// <summary>
        /// To be called by the transport when the connection is restored.
        /// </summary>
        private void OnConnectionUp()
        {
            Logger_Manager.LogInfo("DARabbitMQ Connection UP");
            ConnectionUp?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// To be called by the transport when the connection is lost.
        /// </summary>
        private void OnConnectionDown()
        {
            if (IsConnected)
                Logger_Manager.LogWarn("DARabbitMQ Connection DOWN", true);

            ConnectionDown?.Invoke(this, EventArgs.Empty);
        }
        #endregion
    }
}
