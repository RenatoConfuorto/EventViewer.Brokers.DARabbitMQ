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
    }
}
