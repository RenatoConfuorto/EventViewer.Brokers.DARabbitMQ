using System;
using System.Collections.Generic;
using System.Linq;

using EventViewer.Contract.Models;

namespace EventViewer.Views.DARabbitMQ.Decoders
{
    /// <summary>
    /// Decodes recorded DARabbitMQ messages from a set of files into <see cref="MessageBuffer"/> instances.
    /// A decoder knows nothing about the view that hosts it: it only reports its progress and the
    /// warnings collected while decoding.
    /// </summary>
    public abstract class DecoderBase
    {
        private readonly Dictionary<string, Type> _enabledMessages;
        private readonly Dictionary<string, string> _warnings = new Dictionary<string, string>();

        /// <param name="messages">
        /// Message configuration selected by the user: only the enabled messages whose type could be
        /// resolved are decoded, the others are skipped.
        /// </param>
        protected DecoderBase(IEnumerable<IMessageConfiguration> messages)
        {
            _enabledMessages = (messages ?? Enumerable.Empty<IMessageConfiguration>())
                .Where(m => m != null && m.IsEnabled && m.MessageType != null && !string.IsNullOrEmpty(m.MessageName))
                .GroupBy(m => m.MessageName)
                .ToDictionary(g => g.Key, g => g.First().MessageType);
        }

        /// <summary>
        /// Warnings collected during the last decode, at most one per message.
        /// </summary>
        public IEnumerable<string> Warnings => _warnings.Values;

        /// <summary>
        /// Raised when the total amount of work is known. The unit is decoder specific.
        /// </summary>
        public event EventHandler<int> ProgressInitialized;

        /// <summary>
        /// Raised while decoding, with the work done so far.
        /// </summary>
        public event EventHandler<int> ProgressChanged;

        /// <summary>
        /// Decodes the given files. The messages are returned as they are decoded.
        /// </summary>
        public abstract IEnumerable<MessageBuffer> Decode(IReadOnlyList<string> files);

        protected bool IsMessageEnabled(string messageName)
            => !string.IsNullOrEmpty(messageName) && _enabledMessages.ContainsKey(messageName);

        protected Type GetMessageType(string messageName)
        {
            if (string.IsNullOrEmpty(messageName))
                return null;

            return _enabledMessages.TryGetValue(messageName, out Type messageType) ? messageType : null;
        }

        /// <summary>
        /// Records a warning for a message; only the first warning of each message is kept.
        /// </summary>
        protected void AddWarning(string messageName, string warning)
        {
            if (string.IsNullOrEmpty(messageName) || _warnings.ContainsKey(messageName))
                return;

            _warnings.Add(messageName, warning);
        }

        protected void ClearWarnings() => _warnings.Clear();

        protected void InitProgress(int maximum) => ProgressInitialized?.Invoke(this, maximum);

        protected void ReportProgress(int value) => ProgressChanged?.Invoke(this, value);
    }
}
