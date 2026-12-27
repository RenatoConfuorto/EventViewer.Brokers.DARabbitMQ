namespace Library_DARabbitMQ.Transport
{
    /// <summary>
    /// Result of <see cref="IMiddlewareTransport.Publish"/>.
    /// </summary>
    internal enum SendOutcome
    {
        /// <summary>
        /// Published.
        /// </summary>
        Sent,

        /// <summary>
        /// Not connected: queued by the client, published when the connection is restored.
        /// </summary>
        Queued,

        /// <summary>
        /// Refused by the client.
        /// </summary>
        NotQueued,

        /// <summary>
        /// The transport is not open.
        /// </summary>
        NotConnected,

        /// <summary>
        /// The client threw an exception.
        /// </summary>
        Failed
    }
}
