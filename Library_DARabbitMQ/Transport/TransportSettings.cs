namespace Library_DARabbitMQ.Transport
{
    /// <summary>
    /// Parameters of a connection to the middleware.
    /// </summary>
    internal sealed class TransportSettings
    {
        public string Host { get; set; }
        public int Port { get; set; }

        /// <summary>
        /// First segment of the routing keys: the binding is <c>&lt;Domain&gt;.#</c>.
        /// </summary>
        public string Domain { get; set; }
        public string UserName { get; set; }
        public string Password { get; set; }
        public string VirtualHost { get; set; }
        public string ExchangeName { get; set; }

        /// <summary>
        /// Name of the client: SourceId of the messages it sends.
        /// </summary>
        public string ServiceName { get; set; }

        /// <summary>
        /// <c>x-max-length</c> of the receive queue.
        /// </summary>
        public int QueueMaxLength { get; set; }

        /// <summary>
        /// <c>x-expires</c> of the receive queue, in milliseconds.
        /// </summary>
        public int QueueExpiresMs { get; set; }

        /// <summary>
        /// Folder where DA.MW.Broker looks for its MEF plug-in (DA.MW.Broker.Rabbit.Helper.dll).
        /// </summary>
        public string DllLookupPath { get; set; }

        /// <summary>
        /// Description for the log: the password is never included.
        /// </summary>
        public override string ToString()
            => $"{Host}:{Port}, vhost <{VirtualHost}>, user <{UserName}>, exchange <{ExchangeName}>, domain <{Domain}>, client <{ServiceName}>";
    }
}
