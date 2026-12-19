namespace DARabbitMQ.Common.Definitions.Assignment
{
    /// <summary>
    /// An event not generated and the reason (spec 6.5 step 5).
    /// </summary>
    public class SkippedEvent
    {
        /// <summary>
        /// Event name.
        /// </summary>
        public string EventName { get; set; }

        /// <summary>
        /// Why the event was skipped.
        /// </summary>
        public string Reason { get; set; }
    }
}
