using EventViewer.Contract.Logging;

using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Converts the payload to and from the generated structs with the marshaller (<c>Pack</c>, <c>ByValTStr</c> and
    /// <c>ByValArray</c> come from the attributes of the generated types). It never throws on decoding.
    /// </summary>
    internal sealed class PayloadCodec
    {
        // Message types whose length mismatch was already reported at Warn level (once per type per session)
        private readonly ConcurrentDictionary<string, bool> _lengthMismatchReported = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);

        /// <summary>
        /// Decodes <paramref name="payload"/> into an instance of <paramref name="messageType"/>. With
        /// <paramref name="swap"/> the payload is in PLC byte order (ATT-007): a converted copy is decoded (see
        /// <see cref="SwapMap"/>), the argument is not changed.
        /// </summary>
        public DecodeResult Decode(byte[] payload, Type messageType, bool swap = false)
        {
            if (messageType == null)
                return DecodeResult.Failed(RawMessageReason.NoDefinition, "No message type");

            try
            {
                payload = payload ?? new byte[0];
                int size = Marshal.SizeOf(messageType);
                if (!HasStructLength(payload, size, messageType))
                    return DecodeResult.Failed(RawMessageReason.LengthMismatch,
                        $"Payload of {payload.Length} bytes, {messageType.Name} is {size} bytes");

                if (swap)
                    payload = SwapMap.For(messageType).ApplyToCopy(payload);

                GCHandle handle = GCHandle.Alloc(payload, GCHandleType.Pinned);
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
        /// A payload whose length differs from the size of the struct (shorter or longer) is not decoded: it is
        /// delivered as <see cref="RawMessage"/> with <see cref="RawMessageReason.LengthMismatch"/>, without padding
        /// or truncation (user decision). Reported at Warn level the first time for each type, then at Debug.
        /// </summary>
        private bool HasStructLength(byte[] payload, int structSize, Type messageType)
        {
            if (payload.Length == structSize)
                return true;

            string text = $"Payload of {messageType.Name} of {payload.Length} bytes, the struct is {structSize} bytes: delivered as raw message";
            if (_lengthMismatchReported.TryAdd(messageType.FullName ?? messageType.Name, true))
                Logger_Manager.LogWarn(text + " (further mismatches of this type are logged at debug level)");
            else
                Logger_Manager.LogDebug(text);
            return false;
        }

        /// <summary>
        /// Encodes a struct with the same layout used to decode it. Null <c>ByValArray</c> arrays (also nested) are
        /// encoded as zeros: the instance of the caller is not changed (see <see cref="MarshalSafeCopier"/>). With
        /// <paramref name="swap"/> the bytes are converted to PLC byte order after encoding (ATT-007).
        /// </summary>
        public byte[] Encode(object message, bool swap = false)
        {
            if (message == null)
                throw new ArgumentNullException(nameof(message));

            Type type = message.GetType();
            object safe = MarshalSafeCopier.Copy(message);
            int size = Marshal.SizeOf(type);
            byte[] buffer = new byte[size];
            IntPtr ptr = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(safe, ptr, false);
                try
                {
                    Marshal.Copy(ptr, buffer, 0, size);
                }
                finally
                {
                    Marshal.DestroyStructure(ptr, type);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
            if (swap)
                SwapMap.For(type).Apply(buffer);
            return buffer;
        }
    }
}
