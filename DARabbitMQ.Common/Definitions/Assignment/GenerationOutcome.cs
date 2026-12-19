using System.Collections.Generic;

namespace DARabbitMQ.Common.Definitions.Assignment
{
    /// <summary>
    /// Result of the generation shown in the final summary (spec 6.5 step 5).
    /// </summary>
    public class GenerationOutcome
    {
        /// <summary>
        /// True when the assembly was compiled and written.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Path of the generated assembly.
        /// </summary>
        public string OutputPath { get; set; }

        /// <summary>
        /// Events generated with a struct.
        /// </summary>
        public List<string> GeneratedEvents { get; set; } = new List<string>();

        /// <summary>
        /// Events delivered as RawMessage.
        /// </summary>
        public List<string> RawOnlyEvents { get; set; } = new List<string>();

        /// <summary>
        /// Events not generated, with the reason.
        /// </summary>
        public List<SkippedEvent> SkippedEvents { get; set; } = new List<SkippedEvent>();

        /// <summary>
        /// Compiler errors.
        /// </summary>
        public List<string> CompilerErrors { get; set; } = new List<string>();

        /// <summary>
        /// Warnings.
        /// </summary>
        public List<string> Warnings { get; set; } = new List<string>();
    }
}
