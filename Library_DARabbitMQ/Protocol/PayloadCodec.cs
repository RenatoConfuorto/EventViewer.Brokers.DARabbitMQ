using EventViewer.Contract.Logging;

using System;
using System.Runtime.InteropServices;

namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Converts the payload to and from the generated structs with the marshaller (<c>Pack</c>, <c>ByValTStr</c> and
    /// <c>ByValArray</c> come from the attributes of the generated types). It never throws on decoding.
    /// </summary>
    internal sealed class PayloadCodec
    {
        /// <summary>
        /// Decodes <paramref name="payload"/> into an instance of <paramref name="messageType"/>.
        /// </summary>
        public DecodeResult Decode(byte[] payload, Type messageType)
        {
            if (messageType == null)
                return DecodeResult.Failed(RawMessageReason.NoDefinition, "No message type");

            try
            {
                int size = Marshal.SizeOf(messageType);
                byte[] buffer = ApplyLengthPolicy(payload ?? new byte[0], size, messageType);
                if (buffer == null)
                    return DecodeResult.Failed(RawMessageReason.LengthMismatch,
                        $"Payload of {payload?.Length ?? 0} bytes, {messageType.Name} is {size} bytes");

                GCHandle handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
                try
                {
                    object message = Marshal.PtrToStructure(handle.AddrOfPinnedObject(), messageType);
                    return message == null
                        ? DecodeResult.Failed(RawMessageReason.DecodeError, $"{messageType.Name} decoded as null")
                        : DecodeResult.Decoded(message);
                }
                finally
                {
                    handle.Free();
                }
            }
            catch (Exception ex)
            {
                return DecodeResult.Failed(RawMessageReason.DecodeError, $"{messageType.Name}: {ex.GetType().Name}: {ex.Message}");
            }
        }

        /// <summary>
        /// Policy for a payload whose length differs from the size of the struct.
        /// Returns the buffer to decode (exactly <paramref name="structSize"/> bytes), or null to deliver the message
        /// as <see cref="RawMessage"/> with <see cref="RawMessageReason.LengthMismatch"/>.
        /// </summary>
        // ATT-001: pending user decision. Current behaviour (design document §5): a shorter payload is padded with
        // zeros, a longer one is truncated, and a warning is logged. Switch the policy here only.
        private static byte[] ApplyLengthPolicy(byte[] payload, int structSize, Type messageType)
        {
            if (payload.Length == structSize)
                return payload;

            Logger_Manager.LogWarn(payload.Length < structSize
                ? $"Payload of {messageType.Name} shorter than the struct ({payload.Length} < {structSize} bytes): padded with zeros"
                : $"Payload of {messageType.Name} longer than the struct ({payload.Length} > {structSize} bytes): truncated");

            byte[] buffer = new byte[structSize];
            Buffer.BlockCopy(payload, 0, buffer, 0, Math.Min(payload.Length, structSize));
            return buffer;
        }

        /// <summary>
        /// Encodes a struct with the same layout used to decode it.
        /// </summary>
        public byte[] Encode(object message)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));

            int size = Marshal.SizeOf(message.GetType());
            byte[] buffer = new byte[size];
            IntPtr ptr = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(message, ptr, false);
                Marshal.Copy(ptr, buffer, 0, size);
                Marshal.DestroyStructure(ptr, message.GetType());
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
            return buffer;
        }
    }
}
