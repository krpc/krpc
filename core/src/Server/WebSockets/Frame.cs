using System;

namespace KRPC.Server.WebSockets
{
    sealed class Frame
    {
        public Header Header { get; private set; }

        /// <summary>
        /// The payload, unmasked, or null for a partial frame.
        /// </summary>
        public byte[] Payload { get; private set; }

        /// <summary>
        /// The number of payload bytes received.
        /// </summary>
        public int ReceivedLength { get; private set; }

        // The data a partial frame was read from, and the position of its payload in it
        byte[] data;
        int payloadIndex;

        public byte[] MaskedPayload {
            get {
                if (!Header.Masked)
                    return Payload;
                var bytes = new byte[Payload.Length];
                Array.Copy (Payload, bytes, Payload.Length);
                for (int i = 0; i < Payload.Length; i++)
                    bytes [i] = (byte)(bytes [i] ^ Header.MaskingKey [i % 4]);
                return bytes;
            }
        }

        /// <summary>
        /// Whether only part of the payload has been received.
        /// </summary>
        public bool IsPartial { get; private set; }

        /// <summary>
        /// Length of the frame, its header and payload, in bytes.
        /// </summary>
        public int Length {
            get { return Header.HeaderLength + ReceivedLength; }
        }

        public Frame (OpCode opCode) : this (opCode, new byte[0])
        {
        }

        public Frame (OpCode opCode, byte[] payload)
        {
            Header = new Header (opCode, (ulong)payload.Length);
            Payload = payload;
            ReceivedLength = payload.Length;
        }

        Frame ()
        {
        }

        public byte[] ToBytes ()
        {
            var header = Header.ToBytes ();
            if (Payload.Length == 0)
                return header;
            var bytes = new byte[header.Length + Payload.Length];
            Array.Copy (header, bytes, header.Length);
            Array.Copy (MaskedPayload, 0, bytes, header.Length, Payload.Length);
            return bytes;
        }

        public static Frame FromBytes (byte[] data, int index, int count)
        {
            var frame = new Frame ();
            frame.Header = Header.FromBytes (data, index, count);
            var headerLength = frame.Header.HeaderLength;
            index += headerLength;
            count -= headerLength;
            // A frame must fit in one buffer along with its header
            if (frame.Header.Length > (ulong)(int.MaxValue - headerLength))
                throw new FramingException (1009, "Frame is too large");
            if (frame.Header.Length == 0) {
                frame.Payload = new byte[0];
                return frame;
            }
            if (!frame.Header.Masked)
                throw new FramingException (1002, "Payload is not masked");
            frame.IsPartial = count < (int)frame.Header.Length;
            frame.ReceivedLength = frame.IsPartial ? count : (int)frame.Header.Length;
            // A partial frame is read again as more of it arrives, so its payload is unmasked
            // only on request
            if (frame.IsPartial) {
                frame.data = data;
                frame.payloadIndex = index;
            } else {
                frame.Payload = Unmask (data, index, frame.ReceivedLength, frame.Header.MaskingKey);
            }
            return frame;
        }

        /// <summary>
        /// The payload of a partial frame received so far, unmasked. Read it before the data
        /// the frame was read from changes.
        /// </summary>
        public byte[] ReceivedPayload ()
        {
            return Unmask (data, payloadIndex, ReceivedLength, Header.MaskingKey);
        }

        static byte[] Unmask (byte[] data, int index, int count, byte[] maskingKey)
        {
            var payload = new byte [count];
            for (int i = 0; i < count; i++)
                payload [i] = (byte)(data [index + i] ^ maskingKey [i % 4]);
            return payload;
        }

        /// <summary>
        /// A close frame with no payload.
        /// </summary>
        public static Frame Close ()
        {
            return new Frame (OpCode.Close);
        }

        /// <summary>
        /// A close frame with a status and optional message.
        /// </summary>
        public static Frame Close (ushort status, string message = null)
        {
            if (message == null)
                message = string.Empty;
            var messageBytes = System.Text.Encoding.UTF8.GetBytes (message);
            var payload = new byte [2 + messageBytes.Length];
            payload [0] = (byte)(status >> 8);
            payload [1] = (byte)status;
            Array.Copy (messageBytes, 0, payload, 2, messageBytes.Length);
            return new Frame (OpCode.Close, payload);
        }

        /// <summary>
        /// A close frame with the status from another close frame's payload.
        /// </summary>
        public static Frame Close (byte[] payload)
        {
            return new Frame (OpCode.Close, new [] { payload [0], payload [1] });
        }

        /// <summary>
        /// A pong frame with the payload from a ping frame.
        /// </summary>
        public static Frame Pong (byte[] payload)
        {
            return new Frame (OpCode.Pong, payload);
        }

        /// <summary>
        /// A binary frame with a payload and an optional masking key.
        /// </summary>
        public static Frame Binary (byte[] payload, byte[] maskingKey = null)
        {
            var frame = new Frame (OpCode.Binary, payload);
            if (maskingKey != null)
                frame.Header.MaskingKey = maskingKey;
            return frame;
        }
    }
}
