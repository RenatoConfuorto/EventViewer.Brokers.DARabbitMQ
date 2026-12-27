using System.Text;

namespace DARabbitMQ.Common.Constants
{
    /// <summary>
    /// Names used by the generated message definitions assembly (design document §6). The generator writes them and the
    /// broker service reads them by reflection. They are frozen: recordings serialized with BinaryFormatter identify
    /// the message types by these names.
    /// </summary>
    public static class GeneratedAssemblyCnst
    {
        /// <summary>
        /// Namespace of the generated class.
        /// </summary>
        public const string NAMESPACE = "EventViewer.MessagesDef";

        /// <summary>
        /// Turns an area name into a valid C# identifier: every character that is not a letter, a digit or '_' becomes
        /// '_', and a leading digit gets a '_' prefix.
        /// </summary>
        public static string SanitizeArea(string area)
        {
            if (string.IsNullOrEmpty(area))
                return "_";

            StringBuilder sb = new StringBuilder(area.Length + 1);
            foreach (char c in area)
                sb.Append(char.IsLetterOrDigit(c) && c < 128 || c == '_' ? c : '_');
            if (char.IsDigit(sb[0]))
                sb.Insert(0, '_');
            return sb.ToString();
        }

        /// <summary>
        /// Name of the generated class: ComDefs_&lt;area&gt;.
        /// </summary>
        public static string ComDefsClassName(string area) => "ComDefs_" + SanitizeArea(area);

        /// <summary>
        /// Full name of the generated class, including the namespace.
        /// </summary>
        public static string ComDefsFullClassName(string area) => NAMESPACE + "." + ComDefsClassName(area);

        /// <summary>
        /// Static field Dictionary&lt;Type, string&gt;: message type to event name (MESSAGES_&lt;area&gt;).
        /// </summary>
        public static string MessagesField(string area) => "MESSAGES_" + SanitizeArea(area);

        /// <summary>
        /// Static field Dictionary&lt;string, Type&gt;: event code to message type, generated events only.
        /// </summary>
        public static string CodesField(string area) => "CODES_" + SanitizeArea(area);

        /// <summary>
        /// Static field Dictionary&lt;string, string&gt;: event code to event name, for every imported event (also
        /// the ones without a struct, delivered as RawMessage).
        /// </summary>
        public static string EventNamesField(string area) => "EVENT_NAMES_" + SanitizeArea(area);

        /// <summary>
        /// Constant int: the Pack used to generate the structs.
        /// </summary>
        public static string PackConst(string area) => "PACK_" + SanitizeArea(area);

        /// <summary>
        /// Static field HashSet&lt;string&gt;: codes of the events in PLC byte order (ATT-007), swapped on receive
        /// before decoding and on send after encoding. Absent in older assemblies: no code is swapped.
        /// </summary>
        public static string SwapField(string area) => "SWAP_" + SanitizeArea(area);
    }
}
