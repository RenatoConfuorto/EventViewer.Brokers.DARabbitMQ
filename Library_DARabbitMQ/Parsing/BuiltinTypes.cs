using System;
using System.Collections.Generic;
using DARabbitMQ.Common.Definitions.Analysis;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// C keyword types and the Windows type names known without headers (orchestrator decision D5). MSVC sizes:
    /// <c>long</c> is 4 bytes, <c>enum</c> is an <c>int</c>, <c>bool</c> is 1 byte, <c>BOOL</c> is an <c>int</c>.
    /// </summary>
    internal static class BuiltinTypes
    {
        private static readonly HashSet<string> Keywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "void", "char", "short", "int", "long", "float", "double", "signed", "unsigned", "bool", "_Bool",
            "__int8", "__int16", "__int32", "__int64", "wchar_t"
        };

        private static readonly Dictionary<string, FieldPrimitiveKind> WindowsTypes =
            new Dictionary<string, FieldPrimitiveKind>(StringComparer.Ordinal)
            {
                { "BYTE", FieldPrimitiveKind.UInt8 },
                { "WORD", FieldPrimitiveKind.UInt16 },
                { "DWORD", FieldPrimitiveKind.UInt32 },
                { "BOOL", FieldPrimitiveKind.Int32 },
                { "UINT", FieldPrimitiveKind.UInt32 },
                { "ULONG", FieldPrimitiveKind.UInt32 },
                { "USHORT", FieldPrimitiveKind.UInt16 },
                { "LONG", FieldPrimitiveKind.Int32 },
                { "INT", FieldPrimitiveKind.Int32 },
                { "SHORT", FieldPrimitiveKind.Int16 },
                { "CHAR", FieldPrimitiveKind.Char },
                { "UCHAR", FieldPrimitiveKind.UInt8 },
                { "BOOLEAN", FieldPrimitiveKind.UInt8 },
                { "INT8", FieldPrimitiveKind.Int8 },
                { "UINT8", FieldPrimitiveKind.UInt8 },
                { "INT16", FieldPrimitiveKind.Int16 },
                { "UINT16", FieldPrimitiveKind.UInt16 },
                { "INT32", FieldPrimitiveKind.Int32 },
                { "UINT32", FieldPrimitiveKind.UInt32 },
                { "INT64", FieldPrimitiveKind.Int64 },
                { "UINT64", FieldPrimitiveKind.UInt64 }
            };

        /// <summary>
        /// True for the C keywords that form a builtin type.
        /// </summary>
        public static bool IsKeyword(string word)
        {
            return Keywords.Contains(word);
        }

        /// <summary>
        /// Kind of a Windows type name, null when unknown.
        /// </summary>
        public static FieldPrimitiveKind? FromWindowsName(string name)
        {
            FieldPrimitiveKind kind;
            return WindowsTypes.TryGetValue(name, out kind) ? kind : (FieldPrimitiveKind?)null;
        }

        /// <summary>
        /// Kind of a sequence of C type keywords (e.g. "unsigned short int"); null when invalid or void.
        /// </summary>
        public static FieldPrimitiveKind? FromKeywords(IList<string> words)
        {
            bool isUnsigned = false, isSigned = false;
            int shorts = 0, longs = 0;
            string baseWord = null;
            foreach (string w in words)
            {
                switch (w)
                {
                    case "unsigned": isUnsigned = true; break;
                    case "signed": isSigned = true; break;
                    case "short": shorts++; break;
                    case "long": longs++; break;
                    default:
                        if (baseWord != null && baseWord != w)
                        {
                            return null;
                        }

                        baseWord = w;
                        break;
                }
            }

            switch (baseWord)
            {
                case "void":
                    return null;
                case "char":
                    if (isUnsigned)
                    {
                        return FieldPrimitiveKind.UInt8;
                    }

                    return isSigned ? FieldPrimitiveKind.Int8 : FieldPrimitiveKind.Char;
                case "__int8":
                    return isUnsigned ? FieldPrimitiveKind.UInt8 : FieldPrimitiveKind.Int8;
                case "bool":
                case "_Bool":
                    return FieldPrimitiveKind.Bool8;
                case "wchar_t":
                case "__int16":
                    return isUnsigned || baseWord == "wchar_t" ? FieldPrimitiveKind.UInt16 : FieldPrimitiveKind.Int16;
                case "__int32":
                    return isUnsigned ? FieldPrimitiveKind.UInt32 : FieldPrimitiveKind.Int32;
                case "__int64":
                    return isUnsigned ? FieldPrimitiveKind.UInt64 : FieldPrimitiveKind.Int64;
                case "float":
                    return FieldPrimitiveKind.Float32;
                case "double":
                    return FieldPrimitiveKind.Float64;
                case null:
                case "int":
                    if (shorts > 0)
                    {
                        return isUnsigned ? FieldPrimitiveKind.UInt16 : FieldPrimitiveKind.Int16;
                    }

                    if (longs >= 2)
                    {
                        return isUnsigned ? FieldPrimitiveKind.UInt64 : FieldPrimitiveKind.Int64;
                    }

                    if (baseWord == null && !isUnsigned && !isSigned && longs == 0)
                    {
                        return null;
                    }

                    return isUnsigned ? FieldPrimitiveKind.UInt32 : FieldPrimitiveKind.Int32;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Size in bytes of a primitive kind (0 for Struct).
        /// </summary>
        public static int SizeOf(FieldPrimitiveKind kind)
        {
            switch (kind)
            {
                case FieldPrimitiveKind.Int8:
                case FieldPrimitiveKind.UInt8:
                case FieldPrimitiveKind.Bool8:
                case FieldPrimitiveKind.Char:
                    return 1;
                case FieldPrimitiveKind.Int16:
                case FieldPrimitiveKind.UInt16:
                    return 2;
                case FieldPrimitiveKind.Int32:
                case FieldPrimitiveKind.UInt32:
                case FieldPrimitiveKind.Float32:
                    return 4;
                case FieldPrimitiveKind.Int64:
                case FieldPrimitiveKind.UInt64:
                case FieldPrimitiveKind.Float64:
                    return 8;
                default:
                    return 0;
            }
        }
    }
}
