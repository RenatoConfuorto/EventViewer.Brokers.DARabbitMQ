using System.Collections.Generic;
using System.Text;
using DARabbitMQ.Common.Definitions.Assignment;

namespace DARabbitMQ.Common.Definitions.Merge
{
    /// <summary>
    /// Names of the generated C# event types (spec 6.4, 6.7 Names). The type name never follows a rename of the event:
    /// recordings serialized with BinaryFormatter identify the type by name.
    /// </summary>
    public static class EventTypeNaming
    {
        /// <summary>
        /// Prefix of the type name of a manual event without struct (the spec only covers manual events with a struct).
        /// </summary>
        public const string ManualWithoutStructPrefix = "Event";

        private static readonly HashSet<string> Keywords = new HashSet<string>
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const",
            "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit",
            "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int",
            "interface", "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out",
            "override", "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed",
            "short", "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try",
            "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while"
        };

        /// <summary>
        /// C# type name of an event: the #define name, or &lt;Struct&gt;_&lt;Code&gt; for manual events
        /// (Event_&lt;Code&gt; when a manual event has no struct). The result is a valid identifier.
        /// </summary>
        public static string GetTypeName(EventRow row)
        {
            if (row == null)
                return null;
            if (!row.IsManual)
                return SanitizeIdentifier(row.DefineName);
            return GetManualTypeName(row.StructName, row.Code);
        }

        /// <summary>
        /// C# type name of a manual event.
        /// </summary>
        public static string GetManualTypeName(string structName, string code)
        {
            string prefix = string.IsNullOrWhiteSpace(structName) ? ManualWithoutStructPrefix : structName.Trim();
            return SanitizeIdentifier(prefix + "_" + EventCodeHelper.Normalize(code));
        }

        /// <summary>
        /// Turns a string into a valid C# identifier: invalid characters become '_', a leading digit and C#
        /// keywords get a '_' prefix, an empty string becomes "_".
        /// </summary>
        public static string SanitizeIdentifier(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "_";
            string trimmed = name.Trim();
            var sb = new StringBuilder(trimmed.Length + 1);
            foreach (char c in trimmed)
                sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');
            string result = sb.ToString();
            if (char.IsDigit(result[0]) || Keywords.Contains(result))
                result = "_" + result;
            return result;
        }
    }
}
