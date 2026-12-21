using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.KSA.Utils;
using KRPC.Service.Attributes;
using KRPC.Utils;
using KSA;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// The transfer of propellant between a vehicle's tanks, or of charge between its batteries,
    /// as the game's Resources window sets it up. Obtained from
    /// <see cref="Vehicle.ResourceTransfer"/>.
    /// </summary>
    /// <remarks>
    /// A vehicle has one transfer. It runs from the tanks or batteries on its from side to those
    /// on its to side, until the from side is empty or the to side full. Pumping propellant
    /// draws power. The game does not save the transfer.
    /// </remarks>
    [KRPCClass (Service = "KSA")]
    public class ResourceTransfer : Equatable<ResourceTransfer>, IGameObjectState
    {
        readonly global::KSA.Vehicle vehicle;

        internal ResourceTransfer (global::KSA.Vehicle vehicle)
        {
            this.vehicle = vehicle;
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (ResourceTransfer other)
        {
            return !ReferenceEquals (other, null) && ReferenceEquals (vehicle, other.vehicle);
        }

        /// <summary>
        /// The state of the game object.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return Vehicles.StateOf (vehicle); }
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return vehicle.GetHashCode ();
        }

        PartTree Tree {
            get { return new Vehicle (vehicle).InternalVehicle.Parts; }
        }

        global::KSA.ResourceTransfer Transfer {
            get { return Tree.Transfer; }
        }

        // An edit, as the game's Resources window makes it
        void Apply (TransferEdit edit, global::KSA.Tank tank = null, global::KSA.TransferSide side = global::KSA.TransferSide.From,
            KeyHash? substance = null, float? amount = null, global::KSA.Battery battery = null,
            global::KSA.TransferKind kind = global::KSA.TransferKind.Tanks, ReactantMix mixture = null)
        {
            Transfer.Apply (edit, tank, side, substance, amount, battery, kind, mixture);
        }

        /// <summary>
        /// Whether the transfer moves propellant or charge.
        /// </summary>
        /// <remarks>
        /// Changing it stops the transfer. Adding a tank or a battery sets it.
        /// </remarks>
        [KRPCProperty]
        public TransferKind Kind {
            get { return (TransferKind)Transfer.Kind; }
            set {
                if (!Enum.IsDefined (value))
                    throw new ArgumentOutOfRangeException (nameof (value));
                Apply (TransferEdit.Kind, kind: (global::KSA.TransferKind)value);
            }
        }

        static IList<Tank> Tanks (List<global::KSA.Tank> tanks)
        {
            return tanks.Select (tank => new Tank (new Part (tank.Parent.FullPart), tank)).ToList ();
        }

        static IList<Battery> Batteries (List<global::KSA.Battery> batteries)
        {
            return batteries.Select (battery => new Battery (new Part (battery.Parent.FullPart), battery)).ToList ();
        }

        /// <summary>
        /// The tanks the transfer draws from.
        /// </summary>
        [KRPCProperty]
        public IList<Tank> FromTanks {
            get { return Tanks (Transfer.FromTanks); }
        }

        /// <summary>
        /// The tanks the transfer fills.
        /// </summary>
        [KRPCProperty]
        public IList<Tank> ToTanks {
            get { return Tanks (Transfer.ToTanks); }
        }

        /// <summary>
        /// The batteries the transfer draws from.
        /// </summary>
        [KRPCProperty]
        public IList<Battery> FromBatteries {
            get { return Batteries (Transfer.FromBatteries); }
        }

        /// <summary>
        /// The batteries the transfer charges.
        /// </summary>
        [KRPCProperty]
        public IList<Battery> ToBatteries {
            get { return Batteries (Transfer.ToBatteries); }
        }

        void CheckVehicle (Part part)
        {
            if (!ReferenceEquals (part.InternalPart.Tree, Tree))
                throw new ArgumentException ("The part is not in the vehicle");
        }

        static global::KSA.TransferSide ToSide (TransferSide side)
        {
            if (!Enum.IsDefined (side))
                throw new ArgumentOutOfRangeException (nameof (side));
            return (global::KSA.TransferSide)side;
        }

        /// <summary>
        /// Put a tank on a side of the transfer, and set <see cref="Kind"/> to tanks.
        /// </summary>
        /// <param name="tank">A tank of the vehicle.</param>
        /// <param name="side">The side.</param>
        /// <remarks>
        /// Throws an exception if the tank is not in the vehicle.
        /// </remarks>
        [KRPCMethod]
        public void AddTank (Tank tank, TransferSide side)
        {
            CheckVehicle (tank.Part);
            Apply (TransferEdit.Add, tank.InternalTank, ToSide (side));
        }

        /// <summary>
        /// Take a tank off the transfer.
        /// </summary>
        /// <param name="tank">The tank.</param>
        [KRPCMethod]
        public void RemoveTank (Tank tank)
        {
            CheckVehicle (tank.Part);
            Apply (TransferEdit.Remove, tank.InternalTank);
        }

        /// <summary>
        /// Put a battery on a side of the transfer, and set <see cref="Kind"/> to batteries.
        /// </summary>
        /// <param name="battery">A battery of the vehicle.</param>
        /// <param name="side">The side.</param>
        /// <remarks>
        /// Throws an exception if the battery is not in the vehicle.
        /// </remarks>
        [KRPCMethod]
        public void AddBattery (Battery battery, TransferSide side)
        {
            CheckVehicle (battery.Part);
            Apply (TransferEdit.Add, side: ToSide (side), battery: battery.InternalBattery);
        }

        /// <summary>
        /// Take a battery off the transfer.
        /// </summary>
        /// <param name="battery">The battery.</param>
        [KRPCMethod]
        public void RemoveBattery (Battery battery)
        {
            CheckVehicle (battery.Part);
            Apply (TransferEdit.Remove, battery: battery.InternalBattery);
        }

        /// <summary>
        /// Take every tank and battery off the transfer, and stop it.
        /// </summary>
        [KRPCMethod]
        public void Clear ()
        {
            Apply (TransferEdit.Clear);
        }

        List<SubstancePhase> Substances {
            get {
                var substances = new List<SubstancePhase> ();
                global::KSA.ResourceTransfer.CollectSubstances (Tree, substances);
                return substances;
            }
        }

        List<ReactantMix> MixtureList {
            get {
                var mixtures = new List<ReactantMix> ();
                global::KSA.ResourceTransfer.CollectMixtures (Tree, mixtures);
                return mixtures;
            }
        }

        /// <summary>
        /// The names of the substances the vehicle's tanks hold, which
        /// <see cref="Resource"/> can be set to.
        /// </summary>
        [KRPCProperty]
        public IList<string> Resources {
            get { return Substances.Select (substance => substance.Name).ToList (); }
        }

        /// <summary>
        /// The names of the mixtures the vehicle's tanks are set up for, which
        /// <see cref="Mixture"/> can be set to.
        /// </summary>
        [KRPCProperty]
        public IList<string> Mixtures {
            get { return MixtureList.Select (mixture => mixture.Name).ToList (); }
        }

        /// <summary>
        /// The name of the one substance the transfer moves, or <c>null</c> if it moves every
        /// substance or a mixture.
        /// </summary>
        /// <remarks>
        /// Setting it clears <see cref="Mixture"/>. Throws an exception if no tank of the vehicle
        /// holds the substance. See <see cref="Resources"/>.
        /// </remarks>
        [KRPCProperty (Nullable = true)]
        public string Resource {
            get {
                var hash = Transfer.Substance;
                return hash == null ? null : SubstanceLibrary.TryGetSubstancePhase (hash.Value)?.Name;
            }
            set {
                if (value == null) {
                    Apply (TransferEdit.Substance);
                    return;
                }
                var substance = Substances.FirstOrDefault (s => s.Name == value) ??
                    throw new ArgumentException ("No tank of the vehicle holds " + value);
                Apply (TransferEdit.Substance, substance: substance.Hash);
            }
        }

        /// <summary>
        /// The name of the mixture the transfer moves, at its mix ratio, or <c>null</c> if it
        /// moves no mixture.
        /// </summary>
        /// <remarks>
        /// Setting it clears <see cref="Resource"/>. Throws an exception if no tank of the vehicle
        /// is set up for the mixture. See <see cref="Mixtures"/>.
        /// </remarks>
        [KRPCProperty (Nullable = true)]
        public string Mixture {
            get { return Transfer.Mixture?.Name; }
            set {
                if (value == null) {
                    Apply (TransferEdit.Mixture);
                    return;
                }
                var mixture = MixtureList.FirstOrDefault (m => m.Name == value) ??
                    throw new ArgumentException ("No tank of the vehicle is set up for " + value);
                Apply (TransferEdit.Mixture, mixture: mixture);
            }
        }

        /// <summary>
        /// The amount after which the transfer stops, in kilograms of propellant or joules of
        /// charge. Infinite for no limit.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the amount is not a positive number.
        /// </remarks>
        [KRPCProperty]
        public float AmountLimit {
            get { return Transfer.AmountLimit ?? float.PositiveInfinity; }
            set {
                if (float.IsPositiveInfinity (value)) {
                    Apply (TransferEdit.Amount);
                    return;
                }
                if (!(value > 0) || !float.IsFinite (value))
                    throw new ArgumentOutOfRangeException (nameof (value), "The amount is not a positive number");
                Apply (TransferEdit.Amount, amount: value);
            }
        }

        /// <summary>
        /// The amount the transfer has moved since it started, in kilograms of propellant or
        /// joules of charge.
        /// </summary>
        [KRPCProperty]
        public float Moved {
            get { return Transfer.Moved; }
        }

        /// <summary>
        /// Whether the transfer is running.
        /// </summary>
        /// <remarks>
        /// A running transfer waits while it has no power or the propellant use of its tanks
        /// is off. See <see cref="Block"/>.
        /// </remarks>
        [KRPCProperty]
        public bool Running {
            get { return Transfer.Running; }
        }

        /// <summary>
        /// Why the transfer waits or last stopped, or <see cref="TransferBlock.None"/> if it is
        /// moving or has never run.
        /// </summary>
        [KRPCProperty]
        public TransferBlock Block {
            get { return (TransferBlock)Transfer.Block; }
        }

        /// <summary>
        /// Start the transfer.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the transfer cannot start, with the reason the Resources
        /// window gives.
        /// </remarks>
        [KRPCMethod]
        public void Start ()
        {
            var block = Transfer.CheckStart (Tree);
            if (block != global::KSA.TransferBlock.None)
                throw new InvalidOperationException ("The transfer cannot start: " + (TransferBlock)block);
            Apply (TransferEdit.Start);
        }

        /// <summary>
        /// Stop the transfer.
        /// </summary>
        [KRPCMethod]
        public void Stop ()
        {
            Apply (TransferEdit.Stop);
        }
    }
}
