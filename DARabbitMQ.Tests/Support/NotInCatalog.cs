using System;
using System.Runtime.InteropServices;

namespace DARabbitMQ.Tests.Support
{
    /// <summary>
    /// A struct that is not in any definitions catalog.
    /// </summary>
    [Serializable, StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct NotInCatalog
    {
        public int A;
        public short B;
    }
}
