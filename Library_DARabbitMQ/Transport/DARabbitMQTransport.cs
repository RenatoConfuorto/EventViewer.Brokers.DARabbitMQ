using DA.MW.Broker;
using DA.MW.Broker.Common.Entities;
using DA.MW.Broker.Common.Protocol;

using EventViewer.Contract.Logging;

using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Library_DARabbitMQ.Transport
{
    /// <summary>
    /// Wrapper of the DA.MW.Broker client (DA.CI) with the legacy IMW7 header.
    /// Minimal version: it only opens and closes the connection and reports its state.
    /// </summary>
    internal sealed class DARabbitMQTransport : IDisposable
    {
        // Defaults of the Danieli middleware (design document §4.1), to be moved to DARabbitMQConnectionInfo.
        public const int DEFAULT_PORT = 5672;
        private const string DEFAULT_USER = "guest";
        private const string DEFAULT_PASSWORD = "guest";
        private const string DEFAULT_VIRTUAL_HOST = "/";
        private const string DEFAULT_EXCHANGE = "dca.middleware";
        private const string SERVICE_NAME_PREFIX = "EventViewer-";

        private readonly ManualResetEventSlim _connected = new ManualResetEventSlim(false);
        private IBrokerClient _client;
        private volatile bool _disposing;
        // True after a drop of an established connection, until it is restored
        private volatile bool _lost;

        /// <summary>
        /// Raised when the connection is established again after a drop.
        /// </summary>
        public event EventHandler ConnectionRestored;

        /// <summary>
        /// Raised when the connection is lost (not when it is closed by <see cref="Dispose"/>).
        /// </summary>
        public event EventHandler ConnectionLost;

        public bool IsConnected => _connected.IsSet;

        /// <summary>
        /// Client name: <c>EventViewer-&lt;PID&gt;</c> (at most 20 ASCII characters, no '.': it ends up in the routing key).
        /// </summary>
        public static string ServiceName => SERVICE_NAME_PREFIX + Process.GetCurrentProcess().Id;

        /// <summary>
        /// Creates the client and waits for the first connection.
        /// </summary>
        /// <returns>False when the connection is not established within <paramref name="timeout"/>: the client is closed.</returns>
        public bool Connect(string host, int port, TimeSpan timeout)
        {
            if (_client != null)
                throw new InvalidOperationException("The transport is already connected.");

            ConfigurationParams configuration = new ConfigurationParams()
            {
                BrokerType = BrokerType.RabbitMQ,
                Host = host,
                Port = port,
                ServiceName = ServiceName,
                ExchangeName = DEFAULT_EXCHANGE,
                RabbitUserName = DEFAULT_USER,
                RabbitUserPass = DEFAULT_PASSWORD,
                VirtualHost = DEFAULT_VIRTUAL_HOST,
                UsePlatformProtocol = false,
                DiscardMyOwnMessages = false,
                SingleConnectionAttempt = false
            };

            BrokerClientFactoryParams factoryParams = new BrokerClientFactoryParams(configuration, BrokerUtils.GetBasicTaskScheduler())
            {
                Logger = TransportLoggerFactory.GetLogger(),
                // The MEF plug-in DA.MW.Broker.Rabbit.Helper.dll is deployed next to the broker library
                DllLookupPath = Path.GetDirectoryName(typeof(DARabbitMQTransport).Assembly.Location),
                OnConnectionEstablished = c => OnConnectionEstablished(),
                OnConnectionLost = c => OnConnectionLost(),
            };

            Logger_Manager.LogInfo($"Connecting to RabbitMQ {host}:{port} as <{configuration.ServiceName}>, exchange <{configuration.ExchangeName}>");
            Stopwatch elapsed = Stopwatch.StartNew();

            // The factory makes the first connection attempt synchronously (an unreachable host blocks for the
            // TCP timeout, ~20 s): it runs on a worker thread so that the timeout is respected.
            Task<IBrokerClient> creation = Task.Run(() => BrokerClientFactory.CreateBrokerClient<IMW7MsgHeader>(factoryParams));
            try
            {
                if (creation.Wait(timeout))
                {
                    _client = creation.Result;
                    TimeSpan remaining = timeout - elapsed.Elapsed;
                    if (_connected.Wait(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero))
                        return true;
                }
                else
                {
                    // Close the client as soon as the factory returns, so that no attempt goes on in background
                    creation.ContinueWith(t => (t.Result as IDisposable)?.Dispose(), TaskContinuationOptions.OnlyOnRanToCompletion);
                }
            }
            catch (AggregateException ex)
            {
                Logger_Manager.LogException(ex.InnerException ?? ex);
            }

            Logger_Manager.LogWarn($"RabbitMQ {host}:{port} not reachable within {timeout.TotalSeconds:0} s");
            CloseClient();
            return false;
        }

        private void OnConnectionEstablished()
        {
            // A client abandoned on timeout may still connect before it is closed
            if (_disposing)
                return;

            bool restored = _lost;
            _lost = false;
            _connected.Set();
            Logger_Manager.LogInfo("RabbitMQ connection established");
            if (restored && !_disposing)
                ConnectionRestored?.Invoke(this, EventArgs.Empty);
        }

        private void OnConnectionLost()
        {
            _lost = _connected.IsSet || _lost;
            _connected.Reset();
            if (!_disposing)
                ConnectionLost?.Invoke(this, EventArgs.Empty);
        }

        private void CloseClient()
        {
            _disposing = true;
            try
            {
                (_client as IDisposable)?.Dispose();
            }
            catch (Exception ex)
            {
                Logger_Manager.LogException(ex);
            }
            _client = null;
            _connected.Reset();
        }

        public void Dispose()
        {
            CloseClient();
        }
    }
}
