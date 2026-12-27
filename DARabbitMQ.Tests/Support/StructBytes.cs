using System;
using System.Runtime.InteropServices;

namespace DARabbitMQ.Tests.Support
{
    /// <summary>
    /// Marshal helpers independent from the codec under test.
    /// </summary>
    internal static class StructBytes
    {
        public static byte[] ToBytes(object value)
        {
            int size = Marshal.SizeOf(value.GetType());
            IntPtr p = Marshal.AllocHGlobal(size);
            try
            {
                for (int i = 0; i < size; i++)
                    Marshal.WriteByte(p, i, 0);
                Marshal.StructureToPtr(value, p, false);
                var bytes = new byte[size];
                Marshal.Copy(p, bytes, 0, size);
                return bytes;
            }
            finally
            {
                Marshal.FreeHGlobal(p);
            }
        }
    }
}
