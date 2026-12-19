using DA.MW.Broker;
using DA.MW.Broker.Common;
using DA.MW.Broker.Common.Entities;
using DA.MW.Broker.Common.Protocol;

using DARabbitMQ.Common.Constants;

using EventViewer.Contract.Logging;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Library_DARabbitMQ.Transport
{
    /// <summary>
    /// <see cref="IMiddlewareTransport"/> on the DA.MW.Broker client (DA.CI), legacy IMW7 header.
    /// Every <see cref="Open"/> starts a new generation: the callbacks of the clients of older generations (closed, or
    /// abandoned on timeout) are ignored.
    /// </summary>
    internal sealed class DARabbitMQTransport : IMiddlewareTransport
    {
        private readonly object _sync = new object();
        private readonly ManualResetEventSlim _connected = new ManualResetEventSlim(false);
        private IBrokerClient _client;
        private int _generation;

        public event EventHandler ConnectionEstablished;
        public event EventHandler ConnectionLost;
        public event EventHandler<TransportMessage> MessageReceived;

        public bool IsConnected => _connected.IsSet;

        public bool Open(TransportSettings settings, TimeSpan timeout)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            Close();

            int generation;
            lock (_sync)
            {
                generation = ++_generation;
                _connected.Reset();
            }

            // The exclusive scheduler of the client: callbacks serial and in order (design document §4.3)
            TaskScheduler scheduler = BrokerUtils.GetBasicTaskScheduler();
            TransportLoggerFactory.SetSecret(settings.Password);

            ConfigurationParams configuration = new ConfigurationParams()
            {
                BrokerType = BrokerType.RabbitMQ,
                Host = settings.Host,
                Port = settings.Port,
                Domain = settings.Domain,
                AreaId = 0,
                StationCode = 0,
                ServiceName = settings.ServiceName,
                ExchangeName = settings.ExchangeName,
                RabbitUserName = settings.UserName,
                RabbitUserPass = settings.Password,
                VirtualHost = settings.VirtualHost,
                UsePlatformProtocol = false,
                DiscardMyOwnMessages = false,
                SingleConnectionAttempt = false
            };

            Logger_Manager.LogInfo($"Connecting to RabbitMQ {settings}");
            Stopwatch elapsed = Stopwatch.StartNew();

            try
            {
                BrokerClientFactoryParams factoryParams = new BrokerClientFactoryParams(configuration, scheduler)
                {
                    Logger = TransportLoggerFactory.GetLogger(),
                    DllLookupPath = settings.DllLookupPath,
                    OnConnectionEstablished = c => OnClientConnectionEstablished(generation, scheduler),
                    OnConnectionLost = c => OnClientConnectionLost(generation, scheduler),
                };

                // The factory makes the first connection attempt synchronously (an unreachable host blocks for the
                // TCP timeout, ~20 s): it runs on a worker thread so that the timeout is respected.
                Task<IBrokerClient> creation = Task.Run(() => BrokerClientFactory.CreateBrokerClient<IMW7MsgHeader>(factoryParams));
                if (!creation.Wait(timeout))
                {
                    // Close the client as soon as the factory returns, so that no attempt goes on in background
                    creation.ContinueWith(t => DisposeClient(t.Result), TaskContinuationOptions.OnlyOnRanToCompletion);
                    return Fail(settings, timeout);
                }

                IBrokerClient client = creation.Result;
                lock (_sync)
                {
                    if (generation != _generation)
                    {
                        // Closed while the client was being created
                        DisposeClient(client);
                        return false;
                    }
                    _client = client;
                }

                TimeSpan remaining = timeout - elapsed.Elapsed;
                if (!_connected.Wait(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero))
                    return Fail(settings, timeout);

                BindDomainQueue(client, settings, scheduler, generation);
                return true;
            }
            catch (AggregateException ex)
            {
                Logger_Manager.LogException(ex.InnerException ?? ex);
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
            }
            Close();
            return false;
        }

        private bool Fail(TransportSettings settings, TimeSpan timeout)
        {
            Logger_Manager.LogWarn($"RabbitMQ {settings.Host}:{settings.Port} not reachable within {timeout.TotalSeconds:0} s");
            Close();
            return false;
        }

        /// <summary>
        /// Exclusive queue with a unique name and the single binding <c>&lt;Domain&gt;.#</c> (design document §4.3).
        /// </summary>
        private void BindDomainQueue(IBrokerClient client, TransportSettings settings, TaskScheduler scheduler, int generation)
        {
            BrokerQueueParams queueParams = new BrokerQueueParams()
            {
                IsUniqueName = true,
                Exclusive = true,
                AutoAck = true,
                TaskScheduler = scheduler,
                CreationArgs = new Dictionary<string, object>()
                {
                    { DARabbitMQCnst.QUEUE_ARG_MAX_LENGTH, settings.QueueMaxLength },
                    { DARabbitMQCnst.QUEUE_ARG_EXPIRES, settings.QueueExpiresMs },
                },
            };

            BrokerQueue queue = client.CreateQueue(queueParams, m => OnClientMessage(generation, m));
            string bindingKey = settings.Domain + DARabbitMQCnst.DOMAIN_BINDING_SUFFIX;
            client.Subscribe(queue, new List<string>() { bindingKey });
            Logger_Manager.LogInfo($"Queue <{queue.Name}> bound to <{bindingKey}> (x-max-length {settings.QueueMaxLength}, x-expires {settings.QueueExpiresMs} ms)");
        }

        public void Close()
        {
            IBrokerClient client;
            lock (_sync)
            {
                _generation++;
                client = _client;
                _client = null;
                _connected.Reset();
            }
            DisposeClient(client);
        }

        public SendOutcome Publish(OutgoingMessage message)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));

            IBrokerClient client = _client;
            if (client == null)
                return SendOutcome.NotConnected;

            try
            {
                if (!(client.CreateDefaultMsgHeader() is IMW7MsgHeader header))
                {
                    Logger_Manager.LogError("The DA.MW.Broker client did not create an IMW7 header");
                    return SendOutcome.Failed;
                }
                header.Group = message.Group ?? String.Empty;
                header.Code = message.Code ?? String.Empty;
                header.PlcId = message.PlcId ?? String.Empty;

                SendingResult result = client.SendMessage(new BrokerMessageParams()
                {
                    Header = header,
                    Body = message.Payload ?? new byte[0],
                    RoutingKey = BrokerUtils.CreateRoutingKeyFromHeader(header),
                    SendType = MessageSendType.SendNowOrAddToPublicationQueue
                });

                switch (result)
                {
                    case SendingResult.Sent:
                        return SendOutcome.Sent;
                    case SendingResult.Queued:
                        return SendOutcome.Queued;
                    default:
                        return SendOutcome.NotQueued;
                }
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
                return SendOutcome.Failed;
            }
        }

        public void Dispose()
            => Close();

        private bool IsCurrent(int generation)
            => generation == Volatile.Read(ref _generation);

        private void OnClientConnectionEstablished(int generation, TaskScheduler scheduler)
        {
            if (!IsCurrent(generation))
                return;

            _connected.Set();
            Raise(generation, scheduler, ConnectionEstablished, "established");
        }

        private void OnClientConnectionLost(int generation, TaskScheduler scheduler)
        {
            if (!IsCurrent(generation))
                return;

            // Reconnection attempts also report a lost connection: only the drop of an established one is raised
            bool wasConnected = _connected.IsSet;
            _connected.Reset();
            if (wasConnected)
                Raise(generation, scheduler, ConnectionLost, "lost");
        }

        /// <summary>
        /// Raises a connection event on the exclusive scheduler, in order with the messages.
        /// </summary>
        private void Raise(int generation, TaskScheduler scheduler, EventHandler handler, string state)
        {
            Task.Factory.StartNew(() =>
            {
                if (!IsCurrent(generation))
                    return;
                try
                {
                    Logger_Manager.LogDebug($"RabbitMQ connection {state}");
                    handler?.Invoke(this, EventArgs.Empty);
                }
                catch (Exception ex)
                {
                    Logger_Manager.LogException(ex);
                }
            }, CancellationToken.None, TaskCreationOptions.None, scheduler);
        }

        /// <summary>
        /// Callback of the queue: it runs on the exclusive scheduler and never throws.
        /// </summary>
        private IBrokerMessageAck OnClientMessage(int generation, IBrokerMessage message)
        {
            try
            {
                if (!IsCurrent(generation) || message == null)
                    return null;

                TransportMessage received = new TransportMessage()
                {
                    Payload = message.Body ?? new byte[0],
                    Domain = String.Empty,
                    Group = String.Empty,
                    Code = String.Empty,
                    SourceId = String.Empty,
                    PlcId = String.Empty,
                    RoutingKey = String.Empty,
                };
                if (message.Header is IMW7MsgHeader header)
                {
                    received.Domain = Text(header.Domain);
                    received.Group = Text(header.Group);
                    received.Code = Text(header.Code);
                    received.SourceId = Text(header.SourceId);
                    received.PlcId = Text(header.PlcId);
                    received.AreaId = header.AreaId;
                    received.StationCode = header.StationCode;
                    received.TimeStamp = header.TimeStamp;
                }
                try
                {
                    received.RoutingKey = BrokerUtils.GetMessageRoutingKey(message) ?? String.Empty;
                }
                catch (Exception ex)
                {
                    Logger_Manager.LogDebug($"Routing key not available: {ex.Message}");
                }

                MessageReceived?.Invoke(this, received);
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
            }
            // AutoAck: the value is ignored
            return null;
        }

        private static string Text(MWString value)
            => value == null ? String.Empty : ((string)value ?? String.Empty);

        private static string Text(MWCodeString value)
            => value == null ? String.Empty : ((string)value ?? String.Empty);

        private static void DisposeClient(IBrokerClient client)
        {
            try
            {
                (client as IDisposable)?.Dispose();
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
            }
        }
    }
}
