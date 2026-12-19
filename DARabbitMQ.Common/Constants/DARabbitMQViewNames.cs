namespace DARabbitMQ.Common.Constants
{
    /// <summary>
    /// Names of the views hosted by the DARabbitMQ views module. They are the DI keys of the popups, opened by the
    /// broker library through <c>ViewHelper.OpenPopupDialog</c>.
    /// </summary>
    public static class DARabbitMQViewNames
    {
        /// <summary>
        /// "Import definitions" popup: choice of the sources (Setup mode) and final summary (Summary mode)
        /// (design document §6.5, §8).
        /// </summary>
        public const string ImportDefinitionsView = "DARabbitMQ_ImportDefinitionsView";

        /// <summary>
        /// "Missing definitions" popup (design document §6.6).
        /// </summary>
        public const string MissingDefinitionsView = "DARabbitMQ_MissingDefinitionsView";

        /// <summary>
        /// "Event assignment" popup (design document §6.7).
        /// </summary>
        public const string EventAssignmentView = "DARabbitMQ_EventAssignmentView";
    }
}
