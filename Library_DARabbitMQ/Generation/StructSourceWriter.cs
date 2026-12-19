using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

using DARabbitMQ.Common.Definitions.Analysis;

namespace Library_DARabbitMQ.Generation
{
    /// <summary>
    /// Writes the C# source of one generated struct, in the DAMS shape the application reads by reflection: a
    /// <c>[Serializable]</c> sequential struct, one private field per C field carrying the <c>MarshalAs</c>, one public
    /// property per field carrying the <c>[Description]</c> of the C comment.
    /// </summary>
    internal static class StructSourceWriter
    {
        private const string Interop = "global::System.Runtime.InteropServices.";

        /// <summary>
        /// Appends the struct <paramref name="typeName"/> with the fields of <paramref name="definition"/>.
        /// <paramref name="resolveNestedType"/> gives the C# type name of a nested C struct. The fields must have been
        /// validated with <see cref="CSharpTypeMapper.TryMap"/>: an invalid field throws
        /// <see cref="InvalidOperationException"/>.
        /// </summary>
        public static void Write(StringBuilder sb, string indent, string typeName, StructDefinition definition, int pack,
            Func<string, string> resolveNestedType)
        {
            string inner = indent + "    ";
            string body = inner + "    ";

            sb.Append(indent).AppendLine("[global::System.Serializable]");
            sb.Append(indent).Append("[").Append(Interop).Append("StructLayout(").Append(Interop)
                .Append("LayoutKind.Sequential, Pack = ").Append(pack.ToString(CultureInfo.InvariantCulture))
                .Append(", CharSet = ").Append(Interop).AppendLine("CharSet.Ansi)]");
            sb.Append(indent).Append("public struct ").AppendLine(IdentifierHelper.Escape(typeName));
            sb.Append(indent).AppendLine("{");

            // A member cannot have the name of its enclosing type.
            var used = new HashSet<string>(StringComparer.Ordinal) { typeName };
            bool first = true;
            foreach (StructFieldDefinition field in definition.Fields)
            {
                string nested = field.Kind == FieldPrimitiveKind.Struct ? resolveNestedType(field.NestedStructName) : null;
                FieldMapping mapping;
                string problem;
                if (!CSharpTypeMapper.TryMap(field, nested, out mapping, out problem))
                    throw new InvalidOperationException("Struct '" + definition.Name + "': " + problem);

                if (mapping.SplitCount > 0)
                {
                    // ATT-003, as DAMS: an array of more than one dimension becomes NAME_0 ... NAME_{n-1}, one member
                    // per row of the last dimension, in row-major order (memory layout unchanged).
                    for (int i = 0; i < mapping.SplitCount; i++)
                    {
                        string cName = field.Name + "_" + i.ToString(CultureInfo.InvariantCulture);
                        WriteMember(sb, inner, body, cName, field.Comment, mapping, used, ref first);
                    }
                }
                else
                {
                    WriteMember(sb, inner, body, field.Name, field.Comment, mapping, used, ref first);
                }
            }

            sb.Append(indent).AppendLine("}");
        }

        private static void WriteMember(StringBuilder sb, string inner, string body, string cName, string comment,
            FieldMapping mapping, ISet<string> used, ref bool first)
        {
            string property = IdentifierHelper.MakeUnique(IdentifierHelper.ToPropertyName(cName), used);
            string field = IdentifierHelper.Escape(IdentifierHelper.ToFieldName(property));

            if (!first)
                sb.AppendLine();
            first = false;

            if (mapping.MarshalAsArguments != null)
            {
                sb.Append(inner).Append("[").Append(Interop).Append("MarshalAs(").Append(mapping.MarshalAsArguments)
                    .AppendLine(")]");
            }
            sb.Append(inner).Append("private ").Append(mapping.TypeName).Append(" ").Append(field).AppendLine(";");

            if (!string.IsNullOrWhiteSpace(comment))
            {
                sb.Append(inner).Append("[global::System.ComponentModel.Description(")
                    .Append(CSharpLiteral.String(comment.Trim())).AppendLine(")]");
            }
            sb.Append(inner).Append("public ").Append(mapping.TypeName).Append(" ").AppendLine(property);
            sb.Append(inner).AppendLine("{");
            sb.Append(body).Append("get { return this.").Append(field).AppendLine("; }");
            sb.Append(body).Append("set { this.").Append(field).AppendLine(" = value; }");
            sb.Append(inner).AppendLine("}");
        }
    }
}
