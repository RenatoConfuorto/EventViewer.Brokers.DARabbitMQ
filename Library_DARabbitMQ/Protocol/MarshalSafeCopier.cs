using EventViewer.Contract.Logging;

using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Makes a message marshal-safe before <see cref="Marshal.StructureToPtr(object, IntPtr, bool)"/>: the marshaller
    /// throws on a null <c>ByValArray</c> array, or one whose length is not <c>SizeConst</c>, and the Manual Writer
    /// leaves the arrays of the nested structs null. The fixes are applied to a COPY: the instance of the caller is
    /// never changed. Null strings need no fix (they are marshalled as zeros).
    /// </summary>
    internal static class MarshalSafeCopier
    {
        private const BindingFlags INSTANCE_FIELDS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly MethodInfo MEMBERWISE_CLONE = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// Returns a copy of <paramref name="message"/> in which every <c>ByValArray</c> array (also in nested structs
        /// and in arrays of structs) is not null and has <c>SizeConst</c> elements.
        /// </summary>
        public static object Copy(object message)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));
            return CopyComposite(message, message.GetType().Name);
        }

        private static bool IsComposite(Type type)
            => !type.IsPrimitive && !type.IsEnum && !type.IsArray && type != typeof(string) && type != typeof(decimal)
            && (type.IsValueType || type.IsLayoutSequential || type.IsExplicitLayout);

        /// <summary>
        /// Copy of a struct (or formatted class) with its fields fixed.
        /// </summary>
        private static object CopyComposite(object value, string path)
        {
            // GetObjectValue boxes a copy of a value type; a formatted class is cloned
            object copy = value.GetType().IsValueType
                ? RuntimeHelpers.GetObjectValue(value)
                : MEMBERWISE_CLONE.Invoke(value, null);

            foreach (FieldInfo field in value.GetType().GetFields(INSTANCE_FIELDS))
            {
                Type fieldType = field.FieldType;
                string fieldPath = path + "." + field.Name;
                if (fieldType.IsArray)
                {
                    MarshalAsAttribute marshalAs = field.GetCustomAttribute<MarshalAsAttribute>();
                    if (marshalAs != null && marshalAs.Value == UnmanagedType.ByValArray)
                        field.SetValue(copy, FixArray((Array)field.GetValue(copy), fieldType.GetElementType(), marshalAs.SizeConst, fieldPath));
                }
                else if (IsComposite(fieldType))
                {
                    object nested = field.GetValue(copy);
                    if (nested != null)
                        field.SetValue(copy, CopyComposite(nested, fieldPath));
                }
            }
            return copy;
        }

        /// <summary>
        /// Array of exactly <paramref name="size"/> elements: a null array becomes zero-filled (structs with their own
        /// arrays fixed), a different length is padded with zeros or truncated (logged), structs are copied and fixed.
        /// </summary>
        private static Array FixArray(Array array, Type elementType, int size, string path)
        {
            if (array != null && array.Length != size)
            {
                Logger_Manager.LogWarn($"Send: array {path} has {array.Length} elements, {size} expected: {(array.Length < size ? "padded with zeros" : "truncated")}");
            }

            bool composite = IsComposite(elementType);
            if (array != null && array.Length == size && !composite)
                return array;

            Array fixedArray = Array.CreateInstance(elementType, size);
            int copied = array == null ? 0 : Math.Min(array.Length, size);
            for (int i = 0; i < size; i++)
            {
                object element = i < copied ? array.GetValue(i) : null;
                if (composite)
                {
                    if (element == null)
                        element = CreateDefault(elementType);
                    if (element != null)
                        element = CopyComposite(element, path + "[" + i + "]");
                }
                if (element != null)
                    fixedArray.SetValue(element, i);
            }
            return fixedArray;
        }

        private static object CreateDefault(Type type)
        {
            try
            {
                return Activator.CreateInstance(type);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
