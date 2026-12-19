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

        public static Logger GetLogger()
        {
            lock (_lock)
            {
                if (_factory == null)
                {
                    LoggingConfiguration configuration = new LoggingConfiguration();
                    LoggerManagerTarget target = new LoggerManagerTarget()
                    {
                        Name = "LoggerManager",
                        Layout = "${message}"
                    };
                    configuration.AddRule(LogLevel.Trace, LogLevel.Fatal, target);
                    _factory = new LogFactory(configuration);
                }
                return _factory.GetLogger(LOGGER_NAME);
            }
        }
    }
}
