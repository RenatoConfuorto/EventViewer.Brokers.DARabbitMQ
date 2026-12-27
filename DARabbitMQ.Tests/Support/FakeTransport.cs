using System;
using System.Collections.Generic;
using Library_DARabbitMQ.Transport;

namespace DARabbitMQ.Tests.Support
{
    /// <summary>
    /// In-memory transport: records the published messages, raises the transport events on demand.
    /// Close() raises ConnectionLost, as a real connection that is shut down does.
    /// </summary>
    internal sealed class FakeTransport : IMiddlewareTransport
    {
        public event EventHandler ConnectionEstablished;
        public event EventHandler ConnectionLost;
        public event EventHandler<TransportMessage> MessageReceived;

        public List<OutgoingMessage> Published { get; } = new List<OutgoingMessage>();
        public TransportSettings Settings { get; private set; }
        public bool OpenResult { get; set; } = true;
        public bool Closed { get; private set; }

        public bool IsConnected { get; private set; }

        public bool Open(TransportSettings settings, TimeSpan timeout)
        {
            Settings = settings;
            IsConnected = OpenResult;
            return OpenResult;
        }

        public void Close()
        {
            Closed = true;
            IsConnected = false;
            RaiseConnectionLost();
        }

        public SendOutcome Publish(OutgoingMessage message)
        {
            Published.Add(message);
            return SendOutcome.Sent;
        }

        public void Dispose()
        {
        }

        public void RaiseConnectionLost()
        {
            ConnectionLost?.Invoke(this, EventArgs.Empty);
        }

        public void RaiseConnectionEstablished()
        {
            ConnectionEstablished?.Invoke(this, EventArgs.Empty);
        }

        public void Receive(TransportMessage message)
        {
            MessageReceived?.Invoke(this, message);
        }
    }
}
