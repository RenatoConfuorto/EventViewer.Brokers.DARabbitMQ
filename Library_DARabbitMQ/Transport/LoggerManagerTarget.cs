using EventViewer.Contract.Logging;

using NLog;
using NLog.Targets;

using System;

namespace Library_DARabbitMQ.Transport
{
    /// <summary>
    /// NLog target that forwards the log events of the DA.MW.Broker client to <see cref="Logger_Manager"/>.
    /// The password of the connection is masked in everything it forwards.
    /// </summary>
    [Target("LoggerManager")]
    internal sealed class LoggerManagerTarget : TargetWithLayout
    {
        /// <summary>
        /// Source shown in the application log for the events of the client.
        /// </summary>
        private const string SOURCE = "DA.MW.Broker";

        private const string MASK = "******";

        private volatile string _secret;

        /// <summary>
        /// Text never forwarded to the log (the password of the connection); null or empty for none.
        /// </summary>
        public string Secret
        {
            get => _secret;
            set => _secret = value;
        }

        protected override void Write(LogEventInfo logEvent)
        {
            string message = Redact(RenderLogEvent(Layout, logEvent));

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
                LogException(logEvent.Exception);
        }

        private void LogException(Exception exception)
        {
            string secret = _secret;
            if (!string.IsNullOrEmpty(secret) && exception.ToString().Contains(secret))
                Logger_Manager.LogError(Redact(exception.ToString()), false, SOURCE);
            else
                Logger_Manager.LogException(exception, false, SOURCE);
        }

        private string Redact(string text)
        {
            string secret = _secret;
            if (string.IsNullOrEmpty(secret) || string.IsNullOrEmpty(text))
                return text;
            return text.Replace(secret, MASK);
        }
    }
}
