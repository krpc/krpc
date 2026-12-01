using System;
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
        /// <summary>
        /// The buffer of one depth, which encodes the values at that depth one after another.
        /// Disposing it gives it back.
        /// </summary>
        public sealed class Buffer : IDisposable
        {
            readonly EncodeBuffers owner;
            readonly MemoryStream memory = new MemoryStream ();
            readonly CodedOutputStream stream;
            bool writing;

            internal Buffer (EncodeBuffers buffers)
            {
                owner = buffers;
                stream = new CodedOutputStream (memory);
            }

            /// <summary>
            /// Empty the buffer, and return the stream to write a value to.
            /// </summary>
            public CodedOutputStream Start ()
            {
                // A write that failed can leave bytes in the stream
                if (writing)
                    stream.Flush ();
                memory.SetLength (0);
                writing = true;
                return stream;
            }

            /// <summary>
            /// The bytes written since <see cref="Start"/>.
            /// </summary>
            public ByteString Finish ()
            {
                stream.Flush ();
                writing = false;
                return ByteString.CopyFrom (memory.GetBuffer (), 0, (int)memory.Length);
            }

            public void Dispose ()
            {
                owner.depth--;
            }
        }

        Buffer[] buffers = new Buffer [4];
        int depth;

        /// <summary>
        /// Take the buffer of the next depth.
        /// </summary>
        public Buffer Push ()
        {
            if (depth == buffers.Length)
                Array.Resize (ref buffers, 2 * depth);
            var buffer = buffers [depth];
            if (buffer == null)
                buffer = buffers [depth] = new Buffer (this);
            depth++;
            return buffer;
        }
    }
}
