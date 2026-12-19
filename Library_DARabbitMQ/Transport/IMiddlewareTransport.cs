using System;

namespace Library_DARabbitMQ.Transport
{
    /// <summary>
    /// Connection to the Danieli middleware. It is the only boundary between the broker and the DA.MW.Broker client:
    /// the events are raised serially, in order, on the exclusive scheduler of the client, and the callbacks of a
    /// closed connection are never reported.
    /// </summary>
    internal interface IMiddlewareTransport : IDisposable
    {
        /// <summary>
        /// Raised every time the connection is established (the first time too).
        /// </summary>
        event EventHandler ConnectionEstablished;

        /// <summary>
        /// Raised when an established connection drops (not when it is closed by <see cref="Close"/>).
        /// The client reconnects by itself.
        /// </summary>
        event EventHandler ConnectionLost;

        /// <summary>
        /// Raised for every message received on the domain binding.
        /// </summary>
        event EventHandler<TransportMessage> MessageReceived;

        /// <summary>
        /// True while the connection is established.
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// Creates the client, waits for the first connection and binds the receive queue to the domain.
        /// </summary>
        /// <returns>False when the connection is not established within <paramref name="timeout"/>: the client is closed.</returns>
        bool Open(TransportSettings settings, TimeSpan timeout);

        /// <summary>
        /// Closes the client. Nothing is raised afterwards.
        /// </summary>
        void Close();

        /// <summary>
        /// Publishes a message on the exchange.
        /// </summary>
        SendOutcome Publish(OutgoingMessage message);
    }
}
