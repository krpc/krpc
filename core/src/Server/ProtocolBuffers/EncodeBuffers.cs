using System.Collections.Generic;
using System.IO;
using Google.Protobuf;

namespace KRPC.Server.ProtocolBuffers
{
    /// <summary>
    /// Buffers to encode values into, one per nesting depth, as the items of a value are encoded
    /// while the value's own buffer is in use. A CodedOutputStream allocates 4 KiB, so we reuse
    /// them.
    /// </summary>
    sealed class EncodeBuffers
    {
        sealed class Buffer
        {
            internal readonly MemoryStream Memory = new MemoryStream ();
            internal readonly CodedOutputStream Stream;

            internal Buffer ()
            {
                Stream = new CodedOutputStream (Memory);
            }
        }

        readonly List<Buffer> buffers = new List<Buffer> ();
        int depth;

        /// <summary>
        /// Take the empty buffer of the next depth, to write a value to.
        /// </summary>
        public CodedOutputStream Push ()
        {
            if (depth == buffers.Count)
                buffers.Add (new Buffer ());
            var buffer = buffers [depth++];
            buffer.Memory.SetLength (0);
            return buffer.Stream;
        }

        /// <summary>
        /// Give back the buffer taken last, and return the bytes written to it.
        /// </summary>
        public ByteString Pop ()
        {
            var buffer = buffers [--depth];
            buffer.Stream.Flush ();
            return ByteString.CopyFrom (buffer.Memory.GetBuffer (), 0, (int)buffer.Memory.Length);
        }

        /// <summary>
        /// Give back the buffer taken last, after a write to it failed.
        /// </summary>
        public void Abandon ()
        {
            // The stream may hold the bytes of the failed value, unflushed
            buffers [--depth] = new Buffer ();
        }
    }
}
