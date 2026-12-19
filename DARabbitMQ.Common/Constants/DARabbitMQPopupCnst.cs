namespace DARabbitMQ.Common.Constants
{
    /// <summary>
    /// Parameter keys of the popups hosted by the DARabbitMQ views module, shared with the broker library
    /// that opens them. Parameters are passed as <c>Dictionary&lt;string, object&gt;</c> and contain only
    /// DARabbitMQ.Common types.
    /// </summary>
    public static class DARabbitMQPopupCnst
    {
        /// <summary>
        /// Area name (string).
        /// </summary>
        public const string AREA_PARAM = "DARabbitMQ_Area";

        /// <summary>
        /// Mode of the import popup (<c>ImportPopupMode</c>).
        /// </summary>
        public const string MODE_PARAM = "DARabbitMQ_Mode";

        /// <summary>
        /// Import session (<c>ImportSession</c>).
        /// </summary>
        public const string SESSION_PARAM = "DARabbitMQ_Session";

        /// <summary>
        /// Result of the header analysis (<c>AnalysisResult</c>).
        /// </summary>
        public const string ANALYSIS_PARAM = "DARabbitMQ_Analysis";

        /// <summary>
        /// Generation plan (<c>GenerationPlan</c>).
        /// </summary>
        public const string PLAN_PARAM = "DARabbitMQ_Plan";

        /// <summary>
        /// Outcome of the generation (<c>GenerationOutcome</c>).
        /// </summary>
        public const string OUTCOME_PARAM = "DARabbitMQ_Outcome";
    }
}
