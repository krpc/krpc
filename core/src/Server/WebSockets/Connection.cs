using System;
using System.IO;
using Google.Protobuf;
using KRPC.Server.HttpProtocol;
using KRPC.Server.Message;
using KRPC.Utils;
using SchemaMessage = KRPC.Schema.KRPC.Message;

namespace KRPC.Server.WebSockets
{
    /// <summary>
    /// A websockets connection. It starts with an HTTP upgrade, then carries one message
    /// in each binary websockets message.
    /// </summary>
    sealed class Connection : Message.Connection
    {
        /// <summary>
        /// Whether the HTTP upgrade has completed.
        /// </summary>
        bool upgraded;

        /// <summary>
        /// Whether a close frame has been written.
        /// </summary>
        bool closeSent;

        /// <summary>
        /// Whether a close frame has been received from the client.
        /// </summary>
        bool closeReceived;

        /// <summary>
        /// Payload bytes of a partly received frame still to be discarded while draining.
        /// </summary>
        long discardRemaining;

        /// <summary>
        /// Op code for the fragments.
        /// OpCode.Close indicates we have not started receiving a fragmented message.
        /// </summary>
        OpCode fragmentsOpCode = OpCode.Close;

        /// <summary>
        /// Concatenated payloads for current fragmented message.
        /// </summary>
        readonly MemoryStream fragmentsPayload = new MemoryStream ();

        /// <summary>
        /// The position up to which a text message's fragments are valid UTF-8.
        /// </summary>
        int fragmentsVerifiedPosition;

        readonly AllowedOrigins allowedOrigins;

        public Connection (Server server, IClient<IByteStream> client) : base (server, client)
        {
            allowedOrigins = server.AllowedOrigins;
        }

        protected override bool PartialMessage {
            get { return fragmentsOpCode != OpCode.Close; }
        }

        protected override bool WriteClosed {
            get { return closeSent; }
        }

        protected override void Write (IMessage message)
        {
            // The stream's reader thread can write a pong or a close frame as it reads
            lock (OutputLock) {
                // No frame before the upgrade, where the client reads HTTP, or after a close frame
                if (!upgraded || closeSent)
                    return;
                var size = message.CalculateSize ();
                var header = new Header (OpCode.Binary, (ulong)size).ToBytes ();
                Output.Write (header, 0, header.Length);
                message.WriteTo (Output);
            }
        }

        protected override void HalfClose ()
        {
            if (upgraded) {
                WriteClose (Frame.Close (1000));
            } else {
                var stream = Stream as IHalfClosableStream;
                if (stream != null)
                    stream.HalfClose ();
            }
        }

        void WriteClose (Frame closeFrame)
        {
            lock (OutputLock) {
                if (closeSent)
                    return;
                closeSent = true;
                WriteFrame (closeFrame);
            }
        }

        /// <summary>
        /// Send a control frame, after the messages written before it.
        /// </summary>
        void WriteFrame (Frame frame)
        {
            lock (OutputLock) {
                var bytes = frame.ToBytes ();
                Output.Write (bytes, 0, bytes.Length);
                SendOutput ();
            }
        }

        /// <summary>
        /// End the connection after writing a close frame.
        /// </summary>
        ClientDisconnectedException Fail (Frame closeFrame, string reason)
        {
            Logger.WriteLine ("Invalid WebSockets message from " + Label + ": " + reason, Logger.Severity.Warning);
            WriteClose (closeFrame);
            return new ClientDisconnectedException (reason);
        }

        /// <summary>
        /// Skip the frames received while draining. The client's close frame, received before
        /// or after ours, completes the close.
        /// </summary>
        protected override int Discard (byte[] data, int length, out bool closed)
        {
            closed = closeReceived;
            if (!upgraded || closed)
                return length;
            var offset = 0;
            while (offset < length) {
                if (discardRemaining > 0) {
                    var skip = (int)Math.Min (discardRemaining, length - offset);
                    offset += skip;
                    discardRemaining -= skip;
                    continue;
                }
                Frame frame;
                try {
                    frame = Frame.FromBytes (data, offset, length - offset);
                } catch (FramingException) {
                    // The frame boundaries are lost, so we skip the bytes until the client closes
                    return length;
                } catch (NoRequestException) {
                    break;
                }
                if (frame.Header.OpCode == OpCode.Close) {
                    closed = true;
                    return length;
                }
                offset += frame.Length;
                if (frame.IsPartial)
                    discardRemaining = (long)frame.Header.Length - frame.ReceivedLength;
            }
            return offset;
        }

        // Browsers apply no CORS to WebSockets, so we check the origin of a web page
        void CheckOrigin (HttpRequest request)
        {
            var origin = request.Header ("origin");
            if (origin == null)
                return;
            if (!allowedOrigins.Allows (origin))
                throw new RequestException (403,
                    "Connections from " + origin + " are not allowed. Add the origin to the server's allowed origins.");
        }

        int Upgrade (byte[] data, int offset, int length)
        {
            HttpRequest request;
            try {
                request = ConnectionRequest.Read (data, offset, length);
                if (request == null)
                    return 0;
                CheckOrigin (request);
                Stream.Write (ConnectionRequest.WriteResponse (request.Header ("sec-websocket-key")));
            } catch (RequestException e) {
                var response = ConnectionRequest.Refusal (e);
                Logger.WriteLine ("WebSockets handshake from " + Label + " failed: " + response, Logger.Severity.Warning);
                Stream.Write (response.ToBytes ());
                throw new ClientDisconnectedException ("WebSockets handshake failed");
            }
            upgraded = true;
            return request.Length;
        }

        protected override int Read (ref SchemaMessage message, byte[] data, int offset, int length)
        {
            if (!upgraded)
                return Upgrade (data, offset, length);
            int read = 0;
            while (length > 0) {
                // Read the next frame
                Frame frame;
                try {
                    frame = Frame.FromBytes (data, offset, length);
                } catch (FramingException e) {
                    throw Fail (Frame.Close (e.Status, e.Message), e.Message);
                } catch (NoRequestException) {
                    return read;
                }

                CheckFrame (frame);

                // The op code of the frame, or of the message for a fragment after the first
                var opCode = frame.Header.OpCode;
                if (opCode == OpCode.Continue)
                    opCode = fragmentsOpCode;

                // Partial payload received
                if (frame.IsPartial) {
                    // Check that partially received text frames are valid UTF8
                    if (opCode == OpCode.Text) {
                        var received = frame.ReceivedPayload ();
                        fragmentsPayload.Write (received, 0, received.Length);
                        CheckFragmentsUTF8 ();
                        fragmentsPayload.SetLength (fragmentsPayload.Length - received.Length);
                    }
                    return read;
                }

                var payload = Assemble (frame);
                read += frame.Length;
                offset += frame.Length;
                length -= frame.Length;

                // Handle the frame
                if (opCode == OpCode.Binary) {
                    if (frame.Header.FinalFragment) {
                        try {
                            message = SchemaMessage.Parser.ParseFrom (payload);
                        } catch (InvalidProtocolBufferException e) {
                            throw new MalformedRequestException (e.Message, read);
                        }
                        return read;
                    }
                } else if (opCode == OpCode.Text) {
                    if (frame.Header.FinalFragment) {
                        if (!Text.IsValidUTF8 (payload, 0, payload.Length))
                            throw Fail (Frame.Close (1007, "Malformed UTF8 string"), "malformed UTF8 string");
                        throw Fail (Frame.Close (1003, "Text frames are not permitted"), "text frames are not permitted");
                    } else if (fragmentsPayload.Length > 0) {
                        fragmentsVerifiedPosition = CheckFragmentsUTF8 ();
                    }
                } else if (opCode == OpCode.Ping) {
                    // Send pong with copy of ping's payload
                    WriteFrame (Frame.Pong (frame.Payload));
                } else if (opCode == OpCode.Close) {
                    throw Closed (frame);
                }
            }
            return read;
        }

        void CheckFrame (Frame frame)
        {
            if (frame.Header.Rsv1 || frame.Header.Rsv2 || frame.Header.Rsv3)
                throw Fail (Frame.Close (1002), "RSV bit(s) set in frame header");
            if (frame.Header.OpCode == OpCode.Continue && fragmentsOpCode == OpCode.Close)
                throw Fail (Frame.Close (1002), "message fragment received out of order");
            if (frame.Header.OpCode != OpCode.Continue && !frame.Header.IsControl && fragmentsOpCode != OpCode.Close)
                throw Fail (Frame.Close (1002), "message start fragment received out of order");
            if (!frame.Header.IsControl && fragmentsPayload.Length > int.MaxValue - frame.ReceivedLength)
                throw Fail (Frame.Close (1009, "Message is too large"), "message is too large");
        }

        /// <summary>
        /// Add a complete data frame to the message it is part of. Returns the payload of the
        /// message once its last fragment arrives, or null.
        /// </summary>
        byte[] Assemble (Frame frame)
        {
            if (frame.Header.IsControl)
                return null;
            if (frame.Header.OpCode != OpCode.Continue && !frame.Header.FinalFragment)
                fragmentsOpCode = frame.Header.OpCode;
            if (!frame.Header.FinalFragment) {
                fragmentsPayload.Write (frame.Payload, 0, frame.Payload.Length);
                return null;
            }
            fragmentsOpCode = OpCode.Close;
            if (fragmentsPayload.Length == 0)
                return frame.Payload;
            fragmentsPayload.Write (frame.Payload, 0, frame.Payload.Length);
            var payload = fragmentsPayload.ToArray ();
            fragmentsPayload.SetLength (0);
            fragmentsVerifiedPosition = 0;
            return payload;
        }

        /// <summary>
        /// Check that the fragments of a text message are valid UTF-8, but for a character cut
        /// off at their end. Returns the position up to which they are valid.
        /// </summary>
        int CheckFragmentsUTF8 ()
        {
            var length = (int)fragmentsPayload.Length;
            int truncatedCharLength;
            if (!Text.IsValidTruncatedUTF8 (fragmentsPayload.GetBuffer (), fragmentsVerifiedPosition, length - fragmentsVerifiedPosition, out truncatedCharLength))
                throw Fail (Frame.Close (1007, "Malformed UTF8 string"), "malformed UTF8 string");
            return length - truncatedCharLength;
        }

        /// <summary>
        /// Answer a close frame from the client, then end the connection.
        /// </summary>
        ClientDisconnectedException Closed (Frame frame)
        {
            closeReceived = true;
            if (closeSent)
                return new ClientDisconnectedException ("WebSockets connection closed by the client");
            if (frame.Header.Length == 1)
                return Fail (Frame.Close (1002), "close frame payload of one byte");
            if (frame.Header.Length >= 2) {
                // Get status code from frame
                var status = frame.Payload [0] << 8 | frame.Payload [1];
                if (status < 1000 || status == 1004 || status == 1005 || status == 1006 || status == 1014 || (1015 <= status && status <= 2999))
                    return Fail (Frame.Close (1002), "invalid close status code");
                if (status < 5000) {
                    // Validate the contents as UTF8
                    if (frame.Header.Length > 2 && !Text.IsValidUTF8 (frame.Payload, 2, (int)frame.Header.Length - 2))
                        return Fail (Frame.Close (1002), "malformed UTF8 string");
                    // Send close with a copy of the status
                    WriteClose (Frame.Close (frame.Payload));
                }
                // Close connection with no reply if an undefined status is used
                lock (OutputLock)
                    closeSent = true;
            } else {
                // Send close with no status
                WriteClose (Frame.Close ());
            }
            return new ClientDisconnectedException ("WebSockets connection closed by the client");
        }
    }
}
