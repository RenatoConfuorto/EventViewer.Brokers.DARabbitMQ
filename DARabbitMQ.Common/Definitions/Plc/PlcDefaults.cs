using System;

namespace DARabbitMQ.Common.Definitions.Plc
{
    /// <summary>
    /// Default values of the per-event PLC flags (user decisions ATT-006 / ATT-007). Only the differences from these
    /// defaults are saved as customizations.
    /// </summary>
    public static class PlcDefaults
    {
        /// <summary>
        /// Prefix of the events sent by the PLC (L1 → L2).
        /// </summary>
        public const string L1L2_PREFIX = "L1L2_";

        /// <summary>
        /// Prefix of the events sent to the PLC (L2 → L1).
        /// </summary>
        public const string L2L1_PREFIX = "L2L1_";

        /// <summary>
        /// Suffix of the #define holding the number of items of an L1L2 PLC buffer.
        /// </summary>
        public const string DIM_SUFFIX = "_DIM";

        /// <summary>
        /// Swap is on by default for the #defines starting with L1L2_ or L2L1_ (PLC byte order), off otherwise
        /// (manual events included).
        /// </summary>
        public static bool DefaultSwap(string defineName)
        {
            return defineName != null &&
                   (defineName.StartsWith(L1L2_PREFIX, StringComparison.Ordinal) ||
                    defineName.StartsWith(L2L1_PREFIX, StringComparison.Ordinal));
        }

        /// <summary>
        /// The PLC buffer envelope is on by default for the #defines starting with L1L2_ that have a struct, off
        /// otherwise (manual events included). The default follows the struct: assigning a struct to an L1L2 event
        /// turns it on, unless the user changed the flag.
        /// </summary>
        public static bool DefaultPlcBuffer(string defineName, string structName)
        {
            return defineName != null && !string.IsNullOrWhiteSpace(structName) &&
                   defineName.StartsWith(L1L2_PREFIX, StringComparison.Ordinal);
        }

        /// <summary>
        /// Number of items of the envelope: the _DIM value when positive, otherwise 1.
        /// </summary>
        public static int BufferCount(int? bufferDim)
        {
            return bufferDim.HasValue && bufferDim.Value > 0 ? bufferDim.Value : 1;
        }
    }
}
