using System.Collections.Generic;

namespace DARabbitMQ.Common.Definitions.Import
{
    /// <summary>
    /// Pack proposed in the "Event assignment" popup (spec 6.2, ATT-004).
    /// </summary>
    public class PackProposal
    {
        /// <summary>
        /// Value to preselect.
        /// </summary>
        public int Value { get; set; }

        /// <summary>
        /// Where the value comes from, for the user.
        /// </summary>
        public string Source { get; set; }

        /// <summary>
        /// True when the .vcxproj values differ among themselves: the user must choose.
        /// </summary>
        public bool CandidatesDiffer { get; set; }

        /// <summary>
        /// Warning to show (values of the .vcxproj files different from the saved one, or different among
        /// themselves); null when there is nothing to report.
        /// </summary>
        public string Warning { get; set; }

        /// <summary>
        /// Values read from the .vcxproj files with their provenance, one line each.
        /// </summary>
        public List<string> CandidateDescriptions { get; set; } = new List<string>();
    }
}
