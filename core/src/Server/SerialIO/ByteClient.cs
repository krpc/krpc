using System;

namespace KRPC.Server.SerialIO
{
    sealed class ByteClient : IClient<IByteStream>
    {
        BufferedPort port;
        ByteStream stream;

        public ByteClient (BufferedPort bufferedPort)
        {
            if (bufferedPort == null)
                throw new ArgumentNullException (nameof (bufferedPort));
            Guid = Guid.NewGuid ();
            port = bufferedPort;
            Address = port.PortName;
            stream = new ByteStream (port);
        }

        public string Name {
            get { return Guid.ToString (); }
        }

        public Guid Guid { get; private set; }

        public string Address { get; private set; }

        public IByteStream Stream {
            get { return stream; }
        }

        public bool Connected {
            get { return port != null && port.IsOpen; }
        }

        public void Close ()
        {
            stream.Close ();
            port = null;
        }

        public override bool Equals (object obj)
        {
            return ReferenceEquals (this, obj);
        }

        public bool Equals (IClient<IByteStream> other)
        {
            return ReferenceEquals (this, other);
        }

        public override int GetHashCode ()
        {
            return Guid.GetHashCode ();
        }
    }
}
