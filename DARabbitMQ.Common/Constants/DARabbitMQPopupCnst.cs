namespace DARabbitMQ.Common.Constants
{
    /// <summary>
    /// Parameter keys of the popups hosted by the DARabbitMQ views module, shared with the broker library
    /// that opens them.
    /// </summary>
    public static class DARabbitMQPopupCnst
    {
        #region MessagesConfigurationView
        /// <summary>
        /// Area the configuration belongs to (string).
        /// </summary>
        public const string AREA_PARAM = "Area";

        /// <summary>
        /// Configuration to show
        /// </summary>
        public const string MESSAGES_PARAM = "Messages";

        /// <summary>
        /// True when confirming the view must also persist the configuration (bool). Only the
        /// connection flow stores it: a runtime change must not overwrite the saved configuration.
        /// </summary>
        public const string SAVE_CONFIGURATION_PARAM = "SaveConfiguration";
        #endregion
    }
}
