namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Operation of a <see cref="SwapMap"/> (PLC byte order, ATT-007).
    /// </summary>
    internal enum SwapKind
    {
        /// <summary>
        /// 32-bit values (int, uint, float): the two 16-bit halves are exchanged.
        /// </summary>
        Word32,

        /// <summary>
        /// 64-bit values (long, ulong, double): the order of the four 16-bit words is reversed (assumption, no live
        /// sample).
        /// </summary>
        Word64,

        /// <summary>
        /// Char strings and char arrays: the bytes of each 16-bit pair are exchanged, an odd trailing byte is left.
        /// </summary>
        BytePairs
    }
}
