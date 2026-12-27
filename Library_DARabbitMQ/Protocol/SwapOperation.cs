namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// One operation of a <see cref="SwapMap"/>: a run of values of the same kind starting at <see cref="Offset"/>.
    /// </summary>
    internal struct SwapOperation
    {
        public SwapOperation(int offset, SwapKind kind, int count)
        {
            Offset = offset;
            Kind = kind;
            Count = count;
        }

        /// <summary>
        /// Offset in bytes from the start of the message.
        /// </summary>
        public int Offset { get; }

        public SwapKind Kind { get; }

        /// <summary>
        /// Number of values for <see cref="SwapKind.Word32"/> and <see cref="SwapKind.Word64"/>, number of bytes for
        /// <see cref="SwapKind.BytePairs"/>.
        /// </summary>
        public int Count { get; }

        public override string ToString() => Kind + "@" + Offset + "x" + Count;
    }
}
