using System;

namespace Library_DARabbitMQ.Protocol
{
    /// <summary>
    /// Result of <see cref="PayloadCodec.Decode"/>.
    /// </summary>
    internal sealed class DecodeResult
    {
        private DecodeResult(object message, RawMessageReason failure, string error)
        {
            Message = message;
            Failure = failure;
            Error = error;
        }

        /// <summary>
        /// True when <see cref="Message"/> holds the decoded struct.
        /// </summary>
        public bool Success => Message != null;

        /// <summary>
        /// The decoded struct, null on failure.
        /// </summary>
        public object Message { get; }

        /// <summary>
        /// Why the decoding failed (meaningful only when <see cref="Success"/> is false).
        /// </summary>
        public RawMessageReason Failure { get; }

        /// <summary>
        /// Description of the failure.
        /// </summary>
        public string Error { get; }

        public static DecodeResult Decoded(object message)
            => new DecodeResult(message ?? throw new ArgumentNullException(nameof(message)), RawMessageReason.DecodeError, null);

        public static DecodeResult Failed(RawMessageReason reason, string error)
            => new DecodeResult(null, reason, error);
    }
}
