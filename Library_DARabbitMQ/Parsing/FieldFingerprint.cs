using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using DARabbitMQ.Common.Definitions.Analysis;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Stable hash (SHA1, hex) of the field layout of a struct: names, kinds (or type names when unresolved),
    /// dimensions and, recursively, nested fingerprints. The Pack is not part of it (spec 6.8).
    /// </summary>
    internal static class FieldFingerprint
    {
        /// <summary>
        /// Computes the fingerprint; nested structs must already have theirs. Fields whose type is unresolved are
        /// hashed with their type name.
        /// </summary>
        public static string Compute(StructDefinition definition, Func<string, StructDefinition> findStruct,
            ICollection<StructFieldDefinition> unresolvedFields)
        {
            var builder = new StringBuilder();
            foreach (StructFieldDefinition field in definition.Fields)
            {
                builder.Append(field.Name).Append('|');
                if (field.Kind == FieldPrimitiveKind.Struct)
                {
                    StructDefinition nested = findStruct(field.NestedStructName);
                    builder.Append("struct{").Append(nested?.Fingerprint ?? field.NestedStructName).Append('}');
                }
                else if (unresolvedFields != null && unresolvedFields.Contains(field))
                {
                    builder.Append('?').Append(field.TypeName);
                }
                else
                {
                    builder.Append(field.Kind);
                }

                builder.Append('|').Append(string.Join(",", field.Dimensions)).Append(';');
            }

            using (var sha = SHA1.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(builder.ToString()));
                var hex = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                {
                    hex.Append(b.ToString("x2"));
                }

                return hex.ToString();
            }
        }
    }
}
