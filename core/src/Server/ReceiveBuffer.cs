using System;

namespace KRPC.Server
{
    /// <summary>
    /// The bytes received from a stream and not yet consumed. The buffer doubles in size as it
    /// fills, up to its capacity.
    /// </summary>
    sealed class ReceiveBuffer
    {
        byte[] data;

        public ReceiveBuffer (int initialSize, int capacity)
        {
            data = new byte [initialSize];
            Capacity = capacity;
        }

        /// <summary>
        /// The received bytes, from the start of the array.
        /// </summary>
        public byte[] Data {
            get { return data; }
        }

        /// <summary>
        /// The number of received bytes.
        /// </summary>
        public int Length { get; private set; }

        /// <summary>
        /// The most bytes the buffer holds.
        /// </summary>
        public int Capacity { get; private set; }

        /// <summary>
        /// Read the bytes available from the stream, until the buffer holds
        /// <paramref name="limit"/> bytes, or is full. Returns whether any were read.
        /// </summary>
        public bool Fill (IByteStream stream, int limit = int.MaxValue)
        {
            limit = Math.Min (limit, Capacity);
            var received = false;
            while (Length < limit && stream.DataAvailable) {
                if (Length == data.Length)
                    Array.Resize (ref data, (int)Math.Min ((long)data.Length * 2, Capacity));
                var read = stream.Read (data, Length, Math.Min (data.Length, limit) - Length);
                if (read == 0)
                    break;
                Length += read;
                received = true;
            }
            return received;
        }

        /// <summary>
        /// Drop the first <paramref name="count"/> bytes.
        /// </summary>
        public void Consume (int count)
        {
            if (count >= Length)
                Length = 0;
            else if (count > 0) {
                Array.Copy (data, count, data, 0, Length - count);
                Length -= count;
            }
        }

        /// <summary>
        /// Drop every byte.
        /// </summary>
        public void Clear ()
        {
            Length = 0;
        }
    }
}
