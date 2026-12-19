namespace DARabbitMQ.Common.Definitions.Analysis
{
    /// <summary>
    /// An event code #define and its automatic struct link (spec 6.3).
    /// </summary>
    public class EventDefine
    {
        /// <summary>
        /// Name of the #define.
        /// </summary>
        public string DefineName { get; set; }

        /// <summary>
        /// Event code as decimal string.
        /// </summary>
        public string Code { get; set; }

        /// <summary>
        /// File of the #define.
        /// </summary>
        public string File { get; set; }

        /// <summary>
        /// Line of the #define.
        /// </summary>
        public int Line { get; set; }

        /// <summary>
        /// Trailing comment of the #define.
        /// </summary>
        public string Comment { get; set; }

        /// <summary>
        /// Struct linked automatically, null when none.
        /// </summary>
        public string AutoStructName { get; set; }

        /// <summary>
        /// Rule that produced the automatic link.
        /// </summary>
        public CodeLinkOrigin Origin { get; set; }
    }
}
