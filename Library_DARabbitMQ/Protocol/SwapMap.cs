using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// PLC byte order of a generated message type (user decision ATT-007). The PLC sends 16-bit values in native
    /// order, 32-bit values with their two 16-bit halves exchanged and char strings with the bytes exchanged in pairs;
    /// the map lists where each of them lies in the marshalled layout (<see cref="Marshal.OffsetOf(Type, string)"/> of
    /// every field, recursing into nested structs and arrays of structs) and is built once per type. 8-bit and
    /// 16-bit values are left unchanged; 64-bit values get the order of their four 16-bit words reversed (assumption:
    /// no live sample). Every operation is its own inverse, so the same map converts received payloads (before
    /// decoding) and sent ones (after encoding).
    /// </summary>
    internal sealed class SwapMap
    {
        private const BindingFlags INSTANCE_FIELDS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly ConcurrentDictionary<Type, SwapMap> Cache = new ConcurrentDictionary<Type, SwapMap>();

        private readonly SwapOperation[] _operations;

        private SwapMap(int size, List<SwapOperation> operations)
        {
            Size = size;
            _operations = operations.ToArray();
        }

        /// <summary>
        /// Marshalled size of the type.
        /// </summary>
        public int Size { get; }

        public IReadOnlyList<SwapOperation> Operations => _operations;

        /// <summary>
        /// Map of <paramref name="type"/>, built on first use and cached.
        /// </summary>
        public static SwapMap For(Type type)
        {
            if (type == null)
                throw new ArgumentNullException(nameof(type));
            return Cache.GetOrAdd(type, Build);
        }

        /// <summary>
        /// Converts <paramref name="buffer"/> in place. Values that do not fit entirely in the buffer are left alone.
        /// </summary>
        public void Apply(byte[] buffer)
        {
            if (buffer == null)
                return;
            foreach (SwapOperation op in _operations)
            {
                switch (op.Kind)
                {
                    case SwapKind.Word32:
                        for (int i = 0, p = op.Offset; i < op.Count && p + 4 <= buffer.Length; i++, p += 4)
                        {
                            Exchange(buffer, p, p + 2);
                            Exchange(buffer, p + 1, p + 3);
                        }
                        break;
                    case SwapKind.Word64:
                        for (int i = 0, p = op.Offset; i < op.Count && p + 8 <= buffer.Length; i++, p += 8)
                        {
                            Exchange(buffer, p, p + 6);
                            Exchange(buffer, p + 1, p + 7);
                            Exchange(buffer, p + 2, p + 4);
                            Exchange(buffer, p + 3, p + 5);
                        }
                        break;
                    case SwapKind.BytePairs:
                        for (int p = op.Offset, end = op.Offset + op.Count; p + 1 < end && p + 1 < buffer.Length; p += 2)
                            Exchange(buffer, p, p + 1);
                        break;
                }
            }
        }

        /// <summary>
        /// Converted copy of <paramref name="buffer"/> (the argument is not changed).
        /// </summary>
        public byte[] ApplyToCopy(byte[] buffer)
        {
            if (buffer == null)
                return null;
            byte[] copy = (byte[])buffer.Clone();
            Apply(copy);
            return copy;
        }

        private static SwapMap Build(Type type)
        {
            var operations = new List<SwapOperation>();
            Collect(type, 0, operations);
            return new SwapMap(Marshal.SizeOf(type), operations);
        }

        private static void Collect(Type type, int baseOffset, List<SwapOperation> operations)
        {
            bool ansi = type.StructLayoutAttribute == null || type.StructLayoutAttribute.CharSet != CharSet.Unicode;
            foreach (FieldInfo field in type.GetFields(INSTANCE_FIELDS))
            {
                int offset = baseOffset + (int)Marshal.OffsetOf(type, field.Name);
                MarshalAsAttribute marshalAs = field.GetCustomAttribute<MarshalAsAttribute>();
                Type fieldType = field.FieldType;

                if (fieldType == typeof(string))
                {
                    // ByValTStr: SizeConst one-byte chars (Ansi); Unicode chars are 16-bit and stay unchanged
                    if (marshalAs != null && marshalAs.Value == UnmanagedType.ByValTStr && ansi)
                        AddBytePairs(operations, offset, marshalAs.SizeConst);
                }
                else if (fieldType.IsArray)
                {
                    // Only ByValArray arrays are inline in the struct
                    if (marshalAs != null && marshalAs.Value == UnmanagedType.ByValArray)
                        AddValues(operations, fieldType.GetElementType(), offset, marshalAs.SizeConst, null, ansi);
                }
                else
                {
                    AddValues(operations, fieldType, offset, 1, marshalAs, ansi);
                }
            }
        }

        private static void AddValues(List<SwapOperation> operations, Type type, int offset, int count,
            MarshalAsAttribute marshalAs, bool ansi)
        {
            if (count <= 0)
                return;
            if (type.IsEnum)
                type = Enum.GetUnderlyingType(type);

            if (!type.IsPrimitive)
            {
                if (type.IsValueType || type.IsLayoutSequential || type.IsExplicitLayout)
                {
                    int size = Marshal.SizeOf(type);
                    for (int i = 0; i < count; i++)
                        Collect(type, offset + i * size, operations);
                }
                return;
            }

            switch (Type.GetTypeCode(type))
            {
                case TypeCode.Int32:
                case TypeCode.UInt32:
                case TypeCode.Single:
                    operations.Add(new SwapOperation(offset, SwapKind.Word32, count));
                    break;
                case TypeCode.Int64:
                case TypeCode.UInt64:
                case TypeCode.Double:
                    operations.Add(new SwapOperation(offset, SwapKind.Word64, count));
                    break;
                case TypeCode.Boolean:
                    // Without MarshalAs(U1/I1) a bool is the 4-byte Win32 BOOL
                    bool oneByte = marshalAs != null &&
                                   (marshalAs.Value == UnmanagedType.U1 || marshalAs.Value == UnmanagedType.I1);
                    if (!oneByte)
                        operations.Add(new SwapOperation(offset, SwapKind.Word32, count));
                    break;
                case TypeCode.Char:
                    if (ansi)
                        AddBytePairs(operations, offset, count);
                    break;
            }
        }

        private static void AddBytePairs(List<SwapOperation> operations, int offset, int length)
        {
            if (length >= 2)
                operations.Add(new SwapOperation(offset, SwapKind.BytePairs, length));
        }

        private static void Exchange(byte[] buffer, int a, int b)
        {
            byte tmp = buffer[a];
            buffer[a] = buffer[b];
            buffer[b] = tmp;
        }
    }
}
