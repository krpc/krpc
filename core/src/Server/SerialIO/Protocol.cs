using System;
using System.Collections.Generic;
using System.Globalization;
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
        const string BaudRateKey = "serialio_baud_rate";
        const string DataBitsKey = "serialio_data_bits";
        const string ParityKey = "serialio_parity";
        const string StopBitsKey = "serialio_stop_bits";
        const string FlowControlKey = "serialio_flow_control";

        IList<Setting> settings;

        // The default port name lists the serial devices, so we build the settings on first use
        static IList<Setting> CreateSettings ()
        {
            return new List<Setting> {
                Setting.Text (PortKey, "Port", DefaultPortName (), 255, value => value.Length > 0, "Port name is empty"),
                Setting.Integer (BaudRateKey, "Baud rate", 9600, 0, uint.MaxValue, "Baud rate is not an integer"),
                Setting.Integer (DataBitsKey, "Data bits", 8, 5, 8, "Data bits must be between 5 and 8 inclusive"),
                Setting.Choice (ParityKey, "Parity", "None", Enum.GetNames (typeof (SerialPorts.Parity))),
                Setting.Choice (StopBitsKey, "Stop bits", "One", Enum.GetNames (typeof (SerialPorts.StopBits))),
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
            uint baudRate;
            ushort dataBits;
            SerialPorts.Parity parity;
            SerialPorts.StopBits stopBits;
            uint.TryParse (Value (settings, BaudRateKey), NumberStyles.None, CultureInfo.InvariantCulture, out baudRate);
            ushort.TryParse (Value (settings, DataBitsKey), NumberStyles.None, CultureInfo.InvariantCulture, out dataBits);
            Enum.TryParse (Value (settings, ParityKey), out parity);
            Enum.TryParse (Value (settings, StopBitsKey), out stopBits);
            var flowControlName = Value (settings, FlowControlKey);
            var flowControl = SerialPorts.Handshake.None;
            if (flowControlName == "RequestToSend")
                flowControl = SerialPorts.Handshake.RequestToSend;
            else if (flowControlName != "None")
                Logger.WriteLine ("Unsupported serialio_flow_control '" + flowControlName + "', using None", Logger.Severity.Warning);
            return new Server (new ByteServer (settings.GetValueOrDefault (PortKey, string.Empty), baudRate, dataBits, parity, stopBits, flowControl));
        }
    }
}
