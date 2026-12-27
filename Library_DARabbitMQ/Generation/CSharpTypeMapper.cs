using System.Globalization;

using DARabbitMQ.Common.Definitions.Analysis;

namespace Library_DARabbitMQ.Generation
{
    /// <summary>
    /// Maps a C struct field to its C# type and <c>MarshalAs</c> (design document §6.2, the DAMS StructGen being the
    /// reference of the shape the application expects).
    /// <list type="bullet">
    /// <item>scalars: the C# type of the same size; bool → <c>bool</c> with <c>MarshalAs(U1)</c>; char → <c>char</c>
    /// (one byte with <c>CharSet.Ansi</c>, as in DAMS); nested struct → the generated struct type;</item>
    /// <item>char[N] → <c>string</c>, <c>ByValTStr</c>, <c>SizeConst = N</c>;</item>
    /// <item>other arrays → <c>T[]</c>, <c>ByValArray</c>, <c>SizeConst</c> = last dimension; bool arrays →
    /// <c>byte[]</c> (as DAMS);</item>
    /// <item>arrays of more than one dimension (ATT-003, as DAMS StructGen.AddFieldsToStruct): T[A]...[N] is split
    /// into A·... consecutive members of the 1-D type of T[N] (a string for char), see
    /// <see cref="FieldMapping.SplitCount"/>. DAMS only has two dimensions and no struct arrays: the same rule is
    /// applied to every dimension count and element type.</item>
    /// </list>
    /// </summary>
    internal static class CSharpTypeMapper
    {
        private const string UnmanagedType = "global::System.Runtime.InteropServices.UnmanagedType.";

        /// <summary>
        /// Maps <paramref name="field"/>. <paramref name="nestedTypeName"/> is the C# name of the generated struct when
        /// the field is a nested struct. Returns false, with the reason in <paramref name="problem"/>, when the field
        /// cannot be generated.
        /// </summary>
        public static bool TryMap(StructFieldDefinition field, string nestedTypeName, out FieldMapping mapping,
            out string problem)
        {
            mapping = null;
            problem = null;

            long count = 1;
            foreach (int dim in field.Dimensions)
            {
                if (dim <= 0)
                {
                    problem = "field '" + field.Name + "' has an array dimension of " + dim;
                    return false;
                }
                count *= dim;
                if (count > int.MaxValue)
                {
                    problem = "field '" + field.Name + "' is too large";
                    return false;
                }
            }
            bool isArray = field.Dimensions.Count > 0;
            int length = isArray ? field.Dimensions[field.Dimensions.Count - 1] : 0;
            int splitCount = field.Dimensions.Count > 1 ? (int)(count / length) : 0;

            if (field.Kind == FieldPrimitiveKind.Char && isArray)
            {
                mapping = new FieldMapping
                {
                    TypeName = "string",
                    MarshalAsArguments = UnmanagedType + "ByValTStr, SizeConst = " + Format(length),
                    SplitCount = splitCount
                };
                return true;
            }

            string scalar;
            if (field.Kind == FieldPrimitiveKind.Struct)
            {
                if (string.IsNullOrEmpty(nestedTypeName))
                {
                    problem = "field '" + field.Name + "' has an unresolved struct type '" + field.NestedStructName + "'";
                    return false;
                }
                scalar = nestedTypeName;
            }
            else if (field.Kind == FieldPrimitiveKind.Bool8 && isArray)
            {
                scalar = "byte";
            }
            else if (!TryGetScalarType(field.Kind, out scalar))
            {
                problem = "field '" + field.Name + "' has an unsupported kind " + field.Kind;
                return false;
            }

            if (isArray)
            {
                mapping = new FieldMapping
                {
                    TypeName = scalar + "[]",
                    MarshalAsArguments = UnmanagedType + "ByValArray, SizeConst = " + Format(length),
                    SplitCount = splitCount
                };
            }
            else
            {
                mapping = new FieldMapping
                {
                    TypeName = scalar,
                    MarshalAsArguments = field.Kind == FieldPrimitiveKind.Bool8 ? UnmanagedType + "U1" : null
                };
            }
            return true;
        }

        private static bool TryGetScalarType(FieldPrimitiveKind kind, out string typeName)
        {
            switch (kind)
            {
                case FieldPrimitiveKind.Int8: typeName = "sbyte"; return true;
                case FieldPrimitiveKind.UInt8: typeName = "byte"; return true;
                case FieldPrimitiveKind.Int16: typeName = "short"; return true;
                case FieldPrimitiveKind.UInt16: typeName = "ushort"; return true;
                case FieldPrimitiveKind.Int32: typeName = "int"; return true;
                case FieldPrimitiveKind.UInt32: typeName = "uint"; return true;
                case FieldPrimitiveKind.Int64: typeName = "long"; return true;
                case FieldPrimitiveKind.UInt64: typeName = "ulong"; return true;
                case FieldPrimitiveKind.Float32: typeName = "float"; return true;
                case FieldPrimitiveKind.Float64: typeName = "double"; return true;
                case FieldPrimitiveKind.Bool8: typeName = "bool"; return true;
                case FieldPrimitiveKind.Char: typeName = "char"; return true;
                default: typeName = null; return false;
            }
        }

        private static string Format(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
