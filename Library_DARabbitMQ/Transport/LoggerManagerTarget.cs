using EventViewer.Contract.Logging;

using NLog;
using NLog.Targets;

namespace Library_DARabbitMQ.Transport
{
    /// <summary>
    /// NLog target that forwards the log events of the DA.MW.Broker client to <see cref="Logger_Manager"/>.
    /// </summary>
    [Target("LoggerManager")]
    internal sealed class LoggerManagerTarget : TargetWithLayout
    {
        /// <summary>
        /// Source shown in the application log for the events of the client.
        /// </summary>
        private const string SOURCE = "DA.MW.Broker";

        protected override void Write(LogEventInfo logEvent)
        {
            string message = RenderLogEvent(Layout, logEvent);

            if (logEvent.Level == LogLevel.Fatal)
                Logger_Manager.LogFatal(message, false, SOURCE);
            else if (logEvent.Level == LogLevel.Error)
                Logger_Manager.LogError(message, false, SOURCE);
            else if (logEvent.Level == LogLevel.Warn)
                Logger_Manager.LogWarn(message, false, SOURCE);
            else if (logEvent.Level == LogLevel.Info)
                Logger_Manager.LogInfo(message, false, SOURCE);
            else if (logEvent.Level == LogLevel.Debug)
                Logger_Manager.LogDebug(message, false, SOURCE);
            else
                Logger_Manager.LogDeep(message, false, SOURCE);

            if (logEvent.Exception != null)
                Logger_Manager.LogException(logEvent.Exception, false, SOURCE);
        }
    }
}
