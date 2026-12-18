using System;
using KRPC.Service.Attributes;
using KRPC.Utils;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// A propellant tank. Obtained from <see cref="Part.Tanks"/> or <see cref="Vehicle.Tanks"/>.
    /// </summary>
    /// <remarks>
    /// <see cref="Part.Resources"/> gives the substances held by the tanks of a part.
    /// </remarks>
    [KRPCClass (Service = "KSA")]
    public class Tank : Equatable<Tank>, IGameObjectState
    {
        readonly global::KSA.Tank tank;

        internal Tank (Part part, global::KSA.Tank tank)
        {
            Part = part;
            this.tank = tank;
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (Tank other)
        {
            return !ReferenceEquals (other, null) && ReferenceEquals (tank, other.tank);
        }

        /// <summary>
        /// The state of the game object.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return Part.GameObjectState; }
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return tank.GetHashCode ();
        }

        /// <summary>
        /// The part the tank is in.
        /// </summary>
        [KRPCProperty]
        public Part Part { get; }

        internal global::KSA.Tank InternalTank {
            get {
                _ = Part.InternalPart;
                return tank;
            }
        }

        /// <summary>
        /// The volume of the tank, in cubic meters.
        /// </summary>
        [KRPCProperty]
        public float Volume {
            get { return InternalTank.StorageVolume; }
        }

        /// <summary>
        /// The pressure the tank stores gas at, in pascals. Zero if the tank cannot store gas.
        /// </summary>
        [KRPCProperty]
        public float RatedPressure {
            get { return InternalTank.RatedPressure; }
        }

        /// <summary>
        /// The fraction of the tank's volume that is filled, between 0 and 1.
        /// </summary>
        [KRPCProperty]
        public float FilledFraction {
            get { return InternalTank.FilledFraction (Part.InternalPart.Tree.Moles.States); }
        }

        /// <summary>
        /// Whether engines can draw propellant from the tank.
        /// </summary>
        [KRPCProperty]
        public bool PropellantUseEnabled {
            get { return InternalTank.PropellantUseEnabled; }
            set { InternalTank.PropellantUseEnabled = value; }
        }

        /// <summary>
        /// The direction the tank transfers propellant in.
        /// </summary>
        /// <remarks>
        /// Propellant flows from tanks transferring out to tanks of the same vehicle transferring
        /// in, and the transfer draws battery power. Setting a direction starts the vehicle's
        /// transfer, as the part window's buttons do. See <see cref="Vehicle.ResourceTransfer"/>.
        /// </remarks>
        [KRPCProperty]
        public TankTransferMode TransferMode {
            get {
                switch (Transfer.SideOf (InternalTank)) {
                case global::KSA.TransferSide.From:
                    return TankTransferMode.Out;
                case global::KSA.TransferSide.To:
                    return TankTransferMode.In;
                default:
                    return TankTransferMode.None;
                }
            }
            set {
                if (!Enum.IsDefined (value))
                    throw new ArgumentOutOfRangeException (nameof (value));
                var transfer = Transfer;
                if (value == TankTransferMode.None) {
                    transfer.Apply (global::KSA.TransferEdit.Remove, InternalTank, global::KSA.TransferSide.From, null, null);
                    return;
                }
                var side = value == TankTransferMode.Out ? global::KSA.TransferSide.From : global::KSA.TransferSide.To;
                transfer.Apply (global::KSA.TransferEdit.Add, InternalTank, side, null, null);
                transfer.Apply (global::KSA.TransferEdit.Start, null, side, null, null);
            }
        }

        global::KSA.ResourceTransfer Transfer {
            get { return Part.InternalPart.Tree.Transfer; }
        }
    }
}
