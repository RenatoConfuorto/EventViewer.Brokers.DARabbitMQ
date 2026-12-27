using System.Collections.Generic;

namespace DARabbitMQ.Common.Definitions.Assignment
{
    /// <summary>
    /// A blocking inconsistency: generation is disabled while one remains (spec 6.7).
    /// </summary>
    public class Inconsistency
    {
        /// <summary>
        /// Kind of inconsistency.
        /// </summary>
        public InconsistencyKind Kind { get; set; }

        /// <summary>
        /// Explanation shown on the row.
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// Keys of the rows involved.
        /// </summary>
        public List<string> RelatedKeys { get; set; } = new List<string>();
    }
}
