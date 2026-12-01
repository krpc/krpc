using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KRPC.Utils;
#if NET
using SerialPorts = System.IO.Ports;
#else
using SerialPorts = KRPC.IO.Ports;
#endif

namespace KRPC.Server.SerialIO
{
    /// <summary>
    /// Protocol Buffer messages over a serial port.
    /// </summary>
    public sealed class Protocol : ProtocolDescriptor
    {
        /// <summary>
        /// The id of the protocol.
        /// </summary>
        public const string ProtocolId = "ProtocolBuffersOverSerialIO";

        const string PortKey = "serialio_port";
        internal const string BaudRateKey = "serialio_baud_rate";
        internal const string DataBitsKey = "serialio_data_bits";
        internal const string ParityKey = "serialio_parity";
        internal const string StopBitsKey = "serialio_stop_bits";
        internal const string FlowControlKey = "serialio_flow_control";

        IList<Setting> settings;

        // The default port name lists the serial devices, so we build the settings on first use
        static IList<Setting> CreateSettings ()
        {
            return new List<Setting> {
                Setting.Text (PortKey, "Port", DefaultPortName (), 255, value => value.Length > 0, "Port name is empty"),
                Setting.Integer (BaudRateKey, "Baud rate", 9600, 1, int.MaxValue, "Baud rate must be between 1 and 2147483647"),
                Setting.Integer (DataBitsKey, "Data bits", 8, 5, 8, "Data bits must be between 5 and 8 inclusive"),
                Setting.Choice (ParityKey, "Parity", "None", Enum.GetNames (typeof (SerialPorts.Parity))),
                // A serial port has at least one stop bit
                Setting.Choice (StopBitsKey, "Stop bits", "One", Enum.GetNames (typeof (SerialPorts.StopBits)).Where (x => x != "None").ToList ()),
                Setting.Choice (FlowControlKey, "Flow control", "None", new [] { "None", "RequestToSend" }, new [] { "None", "RTS/CTS" })
            };
        }

        static string DefaultPortName ()
        {
            using (var port = new SerialPorts.SerialPort ())
                return port.PortName;
        }

        /// <inheritdoc/>
        public override string Id {
            get { return ProtocolId; }
        }

        /// <inheritdoc/>
        public override string DisplayName {
            get { return "Protobuf over SerialIO"; }
        }

        /// <inheritdoc/>
        public override string Name {
            get { return "Serial Server"; }
        }

        /// <inheritdoc/>
        public override IList<Setting> Settings {
            get { return settings ?? (settings = CreateSettings ()); }
        }

        /// <inheritdoc/>
        public override IMessageServer Create (IDictionary<string, string> settings)
        {
            var errors = Errors (settings);
            if (errors.Count > 0)
                throw new ServerException (string.Join ("; ", errors.ToArray ()));
            uint baudRate;
            ushort dataBits;
            SerialPorts.Parity parity;
            SerialPorts.StopBits stopBits;
            uint.TryParse (Value (settings, BaudRateKey), NumberStyles.None, CultureInfo.InvariantCulture, out baudRate);
            ushort.TryParse (Value (settings, DataBitsKey), NumberStyles.None, CultureInfo.InvariantCulture, out dataBits);
            Enum.TryParse (Value (settings, ParityKey), out parity);
            Enum.TryParse (Value (settings, StopBitsKey), out stopBits);
            var flowControl = Value (settings, FlowControlKey) == "RequestToSend" ?
                SerialPorts.Handshake.RequestToSend : SerialPorts.Handshake.None;
            return new Server (new ByteServer (settings.GetValueOrDefault (PortKey, string.Empty), baudRate, dataBits, parity, stopBits, flowControl));
        }
    }
}
