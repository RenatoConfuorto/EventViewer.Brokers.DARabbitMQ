using NLog;
using NLog.Config;

namespace Library_DARabbitMQ.Transport
{
    /// <summary>
    /// Creates the <see cref="Logger"/> required by the DA.MW.Broker client. It uses a private
    /// <see cref="LogFactory"/>, so the global NLog configuration of the process is never touched.
    /// </summary>
    internal static class TransportLoggerFactory
    {
        private const string LOGGER_NAME = "DA.MW.Broker";

        private static readonly object _lock = new object();
        private static LogFactory _factory;
        private static LoggerManagerTarget _target;

        public static Logger GetLogger()
        {
            lock (_lock)
            {
                EnsureFactory();
                return _factory.GetLogger(LOGGER_NAME);
            }
        }

        /// <summary>
        /// Sets the text masked in the log of the client (the password of the connection).
        /// </summary>
        public static void SetSecret(string secret)
        {
            lock (_lock)
            {
                EnsureFactory();
                _target.Secret = secret;
            }
        }

        private static void EnsureFactory()
        {
            if (_factory != null)
                return;

            LoggingConfiguration configuration = new LoggingConfiguration();
            _target = new LoggerManagerTarget()
            {
                Name = "LoggerManager",
                Layout = "${message}"
            };
            configuration.AddRule(LogLevel.Trace, LogLevel.Fatal, _target);
            _factory = new LogFactory(configuration);
        }
    }
}
