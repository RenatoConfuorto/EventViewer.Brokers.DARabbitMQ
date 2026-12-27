namespace DARabbitMQ.Common.Definitions.Assignment
{
    /// <summary>
    /// A non-blocking warning on an event row (spec 6.8).
    /// </summary>
    public class RowWarning
    {
        /// <summary>
        /// Kind of warning.
        /// </summary>
        public RowWarningKind Kind { get; set; }

        /// <summary>
        /// Explanation shown to the user.
        /// </summary>
        public string Message { get; set; }
    }
}
