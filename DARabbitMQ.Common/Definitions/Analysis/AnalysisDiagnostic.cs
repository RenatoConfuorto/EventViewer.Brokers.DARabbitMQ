namespace DARabbitMQ.Common.Definitions.Analysis
{
    /// <summary>
    /// A message produced by the analysis.
    /// </summary>
    public class AnalysisDiagnostic
    {
        /// <summary>
        /// Severity.
        /// </summary>
        public DiagnosticSeverity Severity { get; set; }

        /// <summary>
        /// Text of the message.
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// File, if any.
        /// </summary>
        public string File { get; set; }

        /// <summary>
        /// Line, 0 when not applicable.
        /// </summary>
        public int Line { get; set; }
    }
}
