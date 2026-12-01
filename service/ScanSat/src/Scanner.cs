using System;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter;
using KRPC.SpaceCenter.Services.Parts;

namespace KRPC.ScanSat
{
    /// <summary>
    /// The part modules of a SCANsat scanner.
    /// </summary>
    public sealed class ScannerModules : ModuleNames
    {
        /// <summary>
        /// Create the list of names.
        /// </summary>
        public ScannerModules () : base ("SCANsat", "ModuleSCANresourceScanner")
        {
        }
    }

    /// <summary>
    /// A SCANsat scanner on a part. Obtained by calling <see cref="ScanSat.Scanner" /> or
    /// <see cref="ScanSat.Scanners" />.
    /// </summary>
    [KRPCClass (Service = "ScanSat")]
    public class Scanner : NamedModule<ScannerModules>
    {
        internal static bool Is (SpaceCenter.Services.Parts.Part part)
        {
            return API.GetModule (part.InternalPart) != null;
        }

        internal Scanner (SpaceCenter.Services.Parts.Part part)
            : this (part, Reference (part))
        {
        }

        internal Scanner (SpaceCenter.Services.Parts.Part part, ModuleRef reference)
            : base (part, reference)
        {
        }

        static ModuleRef Reference (SpaceCenter.Services.Parts.Part part)
        {
            var module = API.GetModule (part.InternalPart);
            if (module == null)
                throw new ArgumentException ("Part is not a SCANsat scanner");
            return ModuleRef.ForModule (module);
        }

        /// <summary>
        /// The scan types of the scanner.
        /// </summary>
        [KRPCProperty]
        public ScanType ScanTypes {
            get { return (ScanType)API.Module.SensorType (InternalModule) & ScanType.All; }
        }

        /// <summary>
        /// The field of view of the scanner at its best altitude, in degrees.
        /// </summary>
        [KRPCProperty]
        public float FieldOfView {
            get { return API.Module.FieldOfView (InternalModule); }
        }

        /// <summary>
        /// The lowest altitude the scanner scans at, in meters.
        /// </summary>
        [KRPCProperty]
        public float MinAltitude {
            get { return API.Module.MinAltitude (InternalModule); }
        }

        /// <summary>
        /// The highest altitude the scanner scans at, in meters.
        /// </summary>
        [KRPCProperty]
        public float MaxAltitude {
            get { return API.Module.MaxAltitude (InternalModule); }
        }

        /// <summary>
        /// The lowest altitude for the full field of view, in meters.
        /// </summary>
        [KRPCProperty]
        public float BestAltitude {
            get { return API.Module.BestAltitude (InternalModule); }
        }

        /// <summary>
        /// Whether the scanner only scans in daylight, when <see cref="ScanSat.DaylightCheck" />
        /// is on.
        /// </summary>
        [KRPCProperty]
        public bool RequiresLight {
            get { return API.Module.RequireLight (InternalModule); }
        }

        /// <summary>
        /// Returns whether the scanner is switched on, and switches it on or off, as the buttons
        /// of the part do.
        /// </summary>
        /// <remarks>
        /// A resource scanner only switches on when <see cref="ScanSat.InstantResourceScan" />
        /// is off, or <see cref="ScanSat.StockResourceScan" /> is off.
        /// </remarks>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool Active {
            get { return API.Module.Scanning (InternalModule); }
            set {
                var module = InternalModule;
                if (value == API.Module.Scanning (module))
                    return;
                if (!value)
                    API.Module.StopScan (module);
                else if (API.Module.ResourceScanner.IsInstanceOfType (module))
                    API.Module.StartResourceScan (module, new KSPActionParam (KSPActionGroup.None, KSPActionType.Activate));
                else
                    API.Module.StartScan (module);
            }
        }

        /// <summary>
        /// The state of the scanner.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public ScannerState State {
            get {
                var module = InternalModule;
                if (!API.Module.Scanning (module))
                    return ScannerState.Off;
                // SCANsat updates the status of each sensor while it scans. A sensor in darkness
                // keeps its range flags from before.
                var controller = API.Sensor.Controller ();
                var status = controller == null ? null :
                    API.Sensor.Status (controller, Part.InternalPart.vessel, API.Module.SensorType (module));
                if (status == null)
                    return ScannerState.OutOfRange;
                if (API.Sensor.InDarkness (status))
                    return ScannerState.InDarkness;
                if (API.Sensor.BestRange (status))
                    return ScannerState.InBestRange;
                return API.Sensor.InRange (status) ? ScannerState.InRange : ScannerState.OutOfRange;
            }
        }
    }
}
