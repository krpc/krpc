using System;
using System.Globalization;
using System.IO;
using System.Text;
#if NET
using System.IO.Ports;
#else
using KRPC.IO.Ports;
#endif
using KRPC.Utils;

namespace KRPC.Server.SerialIO
{
    /// <summary>
    /// Byte server implementation over serial I/O.
    /// </summary>
    sealed class ByteServer : ByteServerBase, ISettingsText
    {
        readonly string address;
        BufferedPort port;

        /// <summary>
        /// A server on the given serial port, with none or RTS/CTS as its flow control.
        /// </summary>
        public ByteServer (string address, uint baudRate, ushort dataBits, Parity parity, StopBits stopBits,
                           Handshake flowControl) : base ("SerialIO.Server")
        {
            this.address = address;
            BaudRate = baudRate;
            if (dataBits < 5 || dataBits > 8)
                throw new ArgumentException ("Data bits must be 5, 6, 7 or 8", nameof (dataBits));
            DataBits = dataBits;
            Parity = parity;
            StopBits = stopBits;
            if (flowControl != Handshake.None && flowControl != Handshake.RequestToSend)
                throw new ArgumentException ("Flow control must be None or RequestToSend", nameof (flowControl));
            FlowControl = flowControl;
        }

        /// <summary>
        /// Start the server.
        /// </summary>
        public override void Start ()
        {
            if (Running) {
                Logger.WriteLine ("SerialIO.Server: start requested, but server is already running", Logger.Severity.Warning);
                return;
            }
            Logger.WriteLine ("SerialIO.Server: starting " + Address, Logger.Severity.Debug);
            try {
                // The port checks its settings as it is built on .NET, and as it opens on Mono
                var serialPort = new SerialPort (Address, (int)BaudRate, Parity, DataBits, StopBits);
                serialPort.Handshake = FlowControl;
                Logger.WriteLine ("SerialIO.Server: port name = " + Address, Logger.Severity.Debug);
                Logger.WriteLine ("SerialIO.Server: baud rate = " + serialPort.BaudRate, Logger.Severity.Debug);
                Logger.WriteLine ("SerialIO.Server: data bits = " + serialPort.DataBits, Logger.Severity.Debug);
                Logger.WriteLine ("SerialIO.Server: parity = " + serialPort.Parity, Logger.Severity.Debug);
                Logger.WriteLine ("SerialIO.Server: stop bits = " + serialPort.StopBits, Logger.Severity.Debug);
                Logger.WriteLine ("SerialIO.Server: flow control = " + serialPort.Handshake, Logger.Severity.Debug);
                port = new BufferedPort (new SerialPortAdapter (serialPort));
                port.Open();
            } catch (Exception exn) {
                Close ();
                Logger.WriteLine("SerialIO.Server: failed to start server; " + exn, Logger.Severity.Error);
                throw new ServerException(exn.GetType() + ": " + exn.Message, exn);
            }
            Logger.WriteLine ("SerialIO.Server: started successfully", Logger.Severity.Debug);
            RaiseStarted ();
        }

        /// <summary>
        /// Stop the server.
        /// </summary>
        public override void Stop ()
        {
            if (!Running)
                return;
            Logger.WriteLine ("SerialIO.Server: stop requested", Logger.Severity.Debug);
            Close ();
            Logger.WriteLine ("SerialIO.Server: stopped successfully", Logger.Severity.Debug);
            RaiseStopped ();
        }

        void Close ()
        {
            DisconnectClient ();
            if (port != null) {
                port.Close ();
                port = null;
            }
        }

        /// <summary>
        /// Update the server.
        /// </summary>
        public override void Update ()
        {
            // The server is updated whether or not it is running, and has no port when stopped.
            if (port == null)
                return;
            try {
                // The port stops being open once transferring data over it has failed, which the
                // server cannot recover from and so stops.
                if (!port.IsOpen) {
                    Stop ();
                    return;
                }
                if (ConnectedClients.Count == 0 && port.BytesAvailable > 0) {
                    Logger.WriteLine (
                        "SerialIO.Server[" + Address + "]: client connected",
                        Logger.Severity.Debug);
                    Connected (new ByteClient (port));
                    return;
                }
            } catch (IOException) {
                Stop ();
                return;
            }

            if (ConnectedClients.Count > 0 && !ConnectedClients [0].Connected)
                DisconnectClient ();
        }

        /// <summary>
        /// Address the server is listening on. The path of the serial port device.
        /// </summary>
        public override string Address {
            get { return address; }
        }

        /// <summary>
        /// Baud rate.
        /// </summary>
        public uint BaudRate { get; private set; }

        /// <summary>
        /// Number of data bits.
        /// </summary>
        public ushort DataBits { get; private set; }

        /// <summary>
        /// The parity scheme.
        /// </summary>
        public Parity Parity { get; private set; }

        /// <summary>
        /// Number of stop bits.
        /// </summary>
        public StopBits StopBits { get; private set; }

        /// <summary>
        /// Flow control, either none or RTS/CTS.
        /// </summary>
        public Handshake FlowControl { get; private set; }

        /// <summary>
        /// Append the serial line parameters, which the address leaves out.
        /// </summary>
        public void AppendSettings (StringBuilder text)
        {
            text.Append (", ").Append (Protocol.BaudRateKey).Append (" = ").Append (BaudRate.ToString (CultureInfo.InvariantCulture));
            text.Append (", ").Append (Protocol.DataBitsKey).Append (" = ").Append (DataBits.ToString (CultureInfo.InvariantCulture));
            text.Append (", ").Append (Protocol.ParityKey).Append (" = ").Append (Parity);
            text.Append (", ").Append (Protocol.StopBitsKey).Append (" = ").Append (StopBits);
            text.Append (", ").Append (Protocol.FlowControlKey).Append (" = ").Append (FlowControl);
        }

        /// <summary>
        /// Information about the server.
        /// </summary>
        public override string Info {
            get {
                var newline = Environment.NewLine;
                return
                    "Baud rate = " + BaudRate + newline +
                    "Data bits = " + DataBits + newline +
                    "Parity = " + Parity + newline +
                    "Stop bits = " + StopBits + newline +
                    "Flow control = " + (FlowControl == Handshake.RequestToSend ? "RTS/CTS" : "None");
            }
        }

        /// <summary>
        /// Whether the server is running.
        /// </summary>
        public override bool Running {
            get { return port != null; }
        }

        // The port carries one client at a time
        void DisconnectClient ()
        {
            if (ConnectedClients.Count == 0)
                return;
            Disconnect (ConnectedClients [0]);
            ConnectedClients.Clear ();
        }
    }
}
