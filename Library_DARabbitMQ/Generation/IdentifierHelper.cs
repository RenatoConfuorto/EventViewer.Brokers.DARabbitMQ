using System.Collections.Generic;
using System.Text;

using Microsoft.CSharp;

namespace Library_DARabbitMQ.Generation
{
    /// <summary>
    /// Names of the generated C# members (design document §6.7, user decision ATT-003).
    /// <para>
    /// Property names are the C field names unchanged. The application finds the <c>MarshalAs</c> of a property in the
    /// private field named lowerFirst(PropertyName) (<c>EventViewer.Contract.Helpers.Utils.GetArrayPropertyLength</c>),
    /// so the property and its field must differ in the first character: see <see cref="ToPropertyName"/>.
    /// </para>
    /// </summary>
    internal static class IdentifierHelper
    {
        /// <summary>
        /// Prefix of the property name of a C field that does not start with a letter (for example <c>_x</c>).
        /// </summary>
        public const string NonLetterPrefix = "F";

        private static readonly CSharpCodeProvider Provider = new CSharpCodeProvider();

        /// <summary>
        /// Property name of a C field.
        /// <para>
        /// ATT-003 follow-up: the C name is kept unchanged when it starts with an upper-case letter. When it starts
        /// with a lower-case letter only the first letter is upper-cased (<c>diameter</c> → <c>Diameter</c>), because
        /// the backing field lowerFirst(PropertyName) would otherwise have the same name as the property. When it does
        /// not start with a letter (<c>_x</c>) it gets the <see cref="NonLetterPrefix"/> (<c>F_x</c>), for the same
        /// reason. This is the only place of the rule, pending the user's final decision.
        /// </para>
        /// </summary>
        public static string ToPropertyName(string cName) // ATT-003 follow-up
        {
            string name = Sanitize(cName);
            char first = name[0];
            if (char.IsUpper(first))
                return name;
            if (char.IsLower(first))
                return char.ToUpperInvariant(first) + name.Substring(1);
            return NonLetterPrefix + name;
        }

        /// <summary>
        /// Name of the private backing field of a property: lowerFirst(propertyName), as read by
        /// <c>Utils.GetArrayPropertyLength</c>. The property name must start with an upper-case letter.
        /// </summary>
        public static string ToFieldName(string propertyName)
        {
            return char.ToLowerInvariant(propertyName[0]) + propertyName.Substring(1);
        }

        /// <summary>
        /// Identifier as written in the source: C# keywords get the '@' prefix (the metadata name does not change).
        /// </summary>
        public static string Escape(string identifier)
        {
            return Provider.CreateEscapedIdentifier(identifier);
        }

        /// <summary>
        /// Turns a string into a valid identifier: every character that is not an ASCII letter, a digit or '_' becomes
        /// '_', a leading digit gets a '_' prefix, an empty string becomes "_". C# keywords are not handled here: use
        /// <see cref="Escape"/>.
        /// </summary>
        public static string Sanitize(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "_";
            string trimmed = name.Trim();
            var sb = new StringBuilder(trimmed.Length + 1);
            foreach (char c in trimmed)
                sb.Append((char.IsLetterOrDigit(c) && c < 128) || c == '_' ? c : '_');
            if (char.IsDigit(sb[0]))
                sb.Insert(0, '_');
            return sb.ToString();
        }

        /// <summary>
        /// Returns <paramref name="name"/>, or <c>name_2</c>, <c>name_3</c>, ... when it is already in
        /// <paramref name="used"/>; the returned name is added to <paramref name="used"/>.
        /// </summary>
        public static string MakeUnique(string name, ISet<string> used)
        {
            string result = name;
            for (int i = 2; used.Contains(result); i++)
                result = name + "_" + i;
            used.Add(result);
            return result;
        }

        /// <summary>
        /// True when <paramref name="identifier"/> is a valid C# identifier as it is (not a keyword).
        /// </summary>
        public static bool IsValidIdentifier(string identifier)
        {
            return !string.IsNullOrEmpty(identifier) && Provider.IsValidIdentifier(identifier);
        }
    }
}
