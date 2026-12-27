using System;
using System.Collections.Generic;
using System.Linq;
using EventViewer.Contract.Logging;

namespace DARabbitMQ.Tests.Support
{
    /// <summary>
    /// Captures the Logger_Manager output of a test (the logger is static: tests run sequentially).
    /// </summary>
    internal sealed class LogCapture : IDisposable
    {
        private readonly List<string> _lines = new List<string>();

        public LogCapture()
        {
            Logger_Manager.SetDelegates(Sink("DEEP"), Sink("DEBUG"), Sink("INFO"), Sink("WARN"), Sink("ERROR"),
                Sink("FATAL"), (e, n) => { Add("EXCEPTION " + e); return true; });
        }

        public IList<string> Lines
        {
            get { lock (_lines) return _lines.ToList(); }
        }

        public int Count(string level, string text)
        {
            return Lines.Count(l => l.StartsWith(level + " ", StringComparison.Ordinal) && l.Contains(text));
        }

        public bool Has(string level, string text)
        {
            return Count(level, text) > 0;
        }

        public void Dispose()
        {
            Func<string, string, bool> none = (m, n) => true;
            Logger_Manager.SetDelegates(none, none, none, none, none, none, (e, n) => true);
        }

        private Func<string, string, bool> Sink(string level)
        {
            return (message, method) => { Add(level + " " + message); return true; };
        }

        private void Add(string line)
        {
            lock (_lines) _lines.Add(line);
        }
    }
}
