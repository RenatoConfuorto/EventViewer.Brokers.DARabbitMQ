namespace DARabbitMQ.Common.Constants
{
    /// <summary>
    /// Constants of the DARabbitMQ broker shared between the broker library and its views module.
    /// </summary>
    public static class DARabbitMQCnst
    {
        /// <summary>
        /// Name of the broker. Must match the [assembly: Broker("DARabbitMQ")] declared by Library_DARabbitMQ 
        /// </summary>
        public const string BROKER_NAME = "DARabbitMQ";

        /// <summary>
        /// Maximum number of messages that can be subscribed at the same time (adjust to the limits of the transport).
        /// </summary>
        public const int MAX_SUBSCRIBES = 64;

        /// <summary>
        /// Subscriptions the transport reserves for itself (they count against the maximum)
        /// </summary>
        public const int RESERVED_SUBSCRIBES = 0;

        #region Transport defaults (design document §4.1)
        /// <summary>
        /// AMQP port of the RabbitMQ server.
        /// </summary>
        public const int DEFAULT_PORT = 5672;

        /// <summary>
        /// Topic exchange of the Danieli middleware.
        /// </summary>
        public const string DEFAULT_EXCHANGE = "dca.middleware";

        /// <summary>
        /// RabbitMQ virtual host.
        /// </summary>
        public const string DEFAULT_VHOST = "/";

        /// <summary>
        /// RabbitMQ user name.
        /// </summary>
        public const string DEFAULT_USER = "guest";

        /// <summary>
        /// RabbitMQ password.
        /// </summary>
        public const string DEFAULT_PASSWORD = "guest";

        /// <summary>
        /// Time Connect waits for the first connection before giving up (design document §4.4, P7).
        /// </summary>
        public const int CONNECT_TIMEOUT_MS = 8000;

        /// <summary>
        /// Prefix of the client name (ServiceName): <c>EventViewer-&lt;PID&gt;</c>.
        /// </summary>
        public const string SERVICE_NAME_PREFIX = "EventViewer-";

        /// <summary>
        /// Maximum length of the client name: it is an MWString of the IMW7 header (20 characters).
        /// </summary>
        public const int SERVICE_NAME_MAX_LENGTH = 20;

        /// <summary>
        /// Group used when a message is sent without a group (broadcast group of the event server).
        /// </summary>
        public const string DEFAULT_GROUP = "EVNSERVER";
        #endregion

        #region Queue (design document §4.3)
        /// <summary>
        /// Maximum number of messages kept in the receive queue (<c>x-max-length</c>).
        /// </summary>
        // ATT-001: pending user decision (configurable limit, P4). Fixed constant for now, no ConnectionInfo field.
        public const int DEFAULT_QUEUE_MAX_LENGTH = 50000;

        /// <summary>
        /// Time after which the server deletes an unused receive queue (<c>x-expires</c>, milliseconds).
        /// </summary>
        // ATT-001: pending user decision together with DEFAULT_QUEUE_MAX_LENGTH.
        public const int DEFAULT_QUEUE_EXPIRES_MS = 30000;

        /// <summary>
        /// AMQP argument of the maximum queue length.
        /// </summary>
        public const string QUEUE_ARG_MAX_LENGTH = "x-max-length";

        /// <summary>
        /// AMQP argument of the queue expiration.
        /// </summary>
        public const string QUEUE_ARG_EXPIRES = "x-expires";

        /// <summary>
        /// Suffix of the single binding key: <c>&lt;Domain&gt;.#</c> receives the whole traffic of the domain.
        /// </summary>
        public const string DOMAIN_BINDING_SUFFIX = ".#";
        #endregion
    }
}
