using System;
using System.Collections.Generic;
using System.Linq;
using Brutal.Numerics;
using KRPC.KSA.Utils;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.Utils;
using KSA;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// A vehicle in the current system. Obtained from <see cref="KSA.ActiveVehicle"/>
    /// or <see cref="KSA.Vehicles"/>.
    /// </summary>
    /// <remarks>
    /// Docking and undocking replace the vehicles involved, so an object for one of them
    /// throws an exception afterwards.
    /// </remarks>
    [KRPCClass (Service = "KSA")]
    public class Vehicle : Equatable<Vehicle>, IGameObjectState
    {
        // KSA vehicles have no permanent id: the id is the name, and changes on a rename.
        // The object is the identity
        readonly global::KSA.Vehicle vehicle;

        internal Vehicle (global::KSA.Vehicle vehicle)
        {
            this.vehicle = vehicle ?? throw new ArgumentNullException (nameof (vehicle));
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (Vehicle other)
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

        /// <summary>
        /// The KSA vehicle. Throws an exception if it no longer exists.
        /// </summary>
        public global::KSA.Vehicle InternalVehicle {
            get {
                if (!Vehicles.Exists (vehicle))
                    throw new Service.KRPC.ObjectDestroyedException ("The vehicle no longer exists");
                return vehicle;
            }
        }

        /// <summary>
        /// The name of the vehicle, which is unique in the system.
        /// </summary>
        [KRPCProperty]
        public string Name {
            get { return InternalVehicle.Id; }
            set {
                if (!Vehicles.Rename (InternalVehicle, value))
                    throw new ArgumentException ("The name is in use");
            }
        }

        /// <summary>
        /// Destroy the vehicle, killing its crew, as abandoning the vehicle does. Returns once
        /// the vehicle is gone.
        /// </summary>
        /// <remarks>
        /// If the vehicle is the active vehicle, the game hands control to a nearby vehicle.
        /// </remarks>
        [KRPCMethod]
        public Operation Destroy ()
        {
            var v = InternalVehicle;
            InputEvents.VehicleDestroyBuffer.Add (new InputEvents.VehicleDestroyData { Vehicle = v });
            return Operation.Of (Waits.Until (() => !Vehicles.Exists (v)));
        }

        /// <summary>
        /// Whether the vehicle can be recovered: at rest on the surface of the home planet.
        /// </summary>
        [KRPCProperty]
        public bool CanRecover {
            get { return InternalVehicle.CanRecover; }
        }

        /// <summary>
        /// Recover the vehicle, ending its crew's missions, as the game's recover button does.
        /// Returns once the vehicle is gone.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the vehicle cannot be recovered, see <see cref="CanRecover"/>.
        /// </remarks>
        [KRPCMethod]
        public Operation Recover ()
        {
            var v = InternalVehicle;
            if (!v.CanRecover)
                throw new InvalidOperationException ("The vehicle cannot be recovered");
            v.Recover ();
            return Operation.Of (Waits.Until (() => !Vehicles.Exists (v)));
        }

        /// <summary>
        /// The situation of the vehicle.
        /// </summary>
        [KRPCProperty]
        public Situation Situation {
            get { return (Situation)InternalVehicle.Situation; }
        }

        /// <summary>
        /// Whether the game moves the vehicle without simulating the forces on it: along its
        /// orbit, or held on the surface. True in the freefall, landed, floating and bottomed
        /// situations.
        /// </summary>
        [KRPCProperty]
        public bool OnRails {
            get { return InternalVehicle.Situation.IsOnRails (); }
        }

        /// <summary>
        /// Whether the vehicle has launched.
        /// </summary>
        [KRPCProperty]
        public bool HasLaunched {
            get { return InternalVehicle.HasLaunched; }
        }

        /// <summary>
        /// The universal time the vehicle was created, in seconds.
        /// </summary>
        [KRPCProperty]
        public double LaunchTime {
            get { return InternalVehicle.LaunchGameTime.Seconds (); }
        }

        /// <summary>
        /// The total mass of the vehicle, including propellant, in kilograms.
        /// </summary>
        [KRPCProperty]
        public float Mass {
            get { return InternalVehicle.TotalMass; }
        }

        /// <summary>
        /// The mass of the vehicle's parts, without propellant or supplies, in kilograms.
        /// </summary>
        [KRPCProperty]
        public float DryMass {
            get { return Parts.Sum (part => part.DryMass); }
        }

        /// <summary>
        /// The vehicle's inertia tensor about its center of mass, along the axes of
        /// <see cref="ReferenceFrame"/>, in <unit>kg.m^2</unit>, as its three rows.
        /// </summary>
        [KRPCProperty]
        public IList<Tuple<double, double, double>> InertiaTensor {
            get {
                var tensor = Inertia ();
                var result = new List<Tuple<double, double, double>> (3);
                for (var i = 0; i < 3; i++)
                    result.Add (new Tuple<double, double, double> (tensor [i, 0], tensor [i, 1], tensor [i, 2]));
                return result;
            }
        }

        /// <summary>
        /// The vehicle's moments of inertia about the axes of <see cref="ReferenceFrame"/>
        /// through its center of mass, in <unit>kg.m^2</unit>.
        /// </summary>
        [KRPCProperty]
        public Tuple<double, double, double> MomentOfInertia {
            get {
                var tensor = Inertia ();
                return new Tuple<double, double, double> (tensor [0, 0], tensor [1, 1], tensor [2, 2]);
            }
        }

        // The game's inertia tensor is along the vehicle's body axes, and the vehicle's
        // reference frame has the axes of its control part
        double[,] Inertia ()
        {
            var v = InternalVehicle;
            var inertia = v.TotalMassPropsBody.Inertia;
            var axes = new [] { double3.UnitX, double3.UnitY, double3.UnitZ };
            var helmAxes = axes.Select (axis => axis.Transform (v.Helm2Body)).ToArray ();
            var result = new double [3, 3];
            for (var j = 0; j < 3; j++) {
                var a = helmAxes [j];
                var product = new double3 (
                    inertia.XX * a.X + inertia.YX * a.Y + inertia.ZX * a.Z,
                    inertia.YX * a.X + inertia.YY * a.Y + inertia.ZY * a.Z,
                    inertia.ZX * a.X + inertia.ZY * a.Y + inertia.ZZ * a.Z);
                for (var i = 0; i < 3; i++)
                    result [i, j] = double3.Dot (helmAxes [i], product);
            }
            return result;
        }

        /// <summary>
        /// The torque the vehicle's RCS thrusters can give about each axis of its control
        /// frame, in <unit>N.m</unit>. Each is the smaller of the torques in the two
        /// directions about the axis.
        /// </summary>
        /// <remarks>
        /// The control frame has the axes of <see cref="ReferenceFrame"/>, unless the flight
        /// computer steers along the thrust. The thrusters give this torque while
        /// <see cref="Control.RCS"/> is on.
        /// </remarks>
        [KRPCProperty]
        public Tuple<double, double, double> AvailableRCSTorque {
            get {
                if (!ModuleStateful<ThrusterController, ThrusterControllerState, ThrusterControllerGlobalState, EmptyStruct>.TryGetFrom (
                    InternalVehicle.Parts.States, out var states))
                    return new Tuple<double, double, double> (0, 0, 0);
                var torque = states.GlobalState.Authority.TotalTorque;
                return new Tuple<double, double, double> (torque.X, torque.Y, torque.Z);
            }
        }

        /// <summary>
        /// The vehicle's acceleration from the forces on it other than gravity, in
        /// <unit>m/s^2</unit>.
        /// </summary>
        /// <param name="referenceFrame">The reference frame of the acceleration.</param>
        /// <remarks>
        /// The game measures it over the last physics step. Its length divided by standard
        /// gravity is <see cref="Flight.GForce"/>.
        /// </remarks>
        [KRPCMethod]
        public Tuple<double, double, double> Acceleration (ReferenceFrame referenceFrame)
        {
            var v = InternalVehicle;
            return Vectors.ToTuple (referenceFrame.DirectionFromEcl (v.AccelerationBody.Transform (v.Body2Cce)));
        }

        /// <summary>
        /// The vehicle's angular acceleration, in <unit>rad/s^2</unit>. The vector points
        /// along the axis of rotation.
        /// </summary>
        /// <param name="referenceFrame">The reference frame of the angular acceleration.</param>
        /// <remarks>
        /// The game measures it over the last physics step.
        /// </remarks>
        [KRPCMethod]
        public Tuple<double, double, double> AngularAcceleration (ReferenceFrame referenceFrame)
        {
            var v = InternalVehicle;
            return Vectors.ToTuple (referenceFrame.DirectionFromEcl (v.AngularAccelerationBody.Transform (v.Body2Cce)));
        }

        /// <summary>
        /// The mass of the propellant in the vehicle, in kilograms.
        /// </summary>
        [KRPCProperty]
        public float PropellantMass {
            get { return InternalVehicle.PropellantMass; }
        }

        /// <summary>
        /// The thrust of the active engines that have propellant, at full throttle and the
        /// current atmospheric pressure, in Newtons.
        /// </summary>
        [KRPCProperty]
        public float AvailableThrust {
            get {
                return (float)Utils.Engines.Performance (InternalVehicle, fullThrottle: true).thrust;
            }
        }

        /// <summary>
        /// The thrust of the engines at their current throttle and the current atmospheric
        /// pressure, in Newtons.
        /// </summary>
        [KRPCProperty]
        public float Thrust {
            get { return (float)Utils.Engines.Performance (InternalVehicle, fullThrottle: false).thrust; }
        }

        /// <summary>
        /// The combined specific impulse of the active engines that have propellant, at the
        /// current atmospheric pressure, in seconds. Zero when no engine is active.
        /// </summary>
        [KRPCProperty]
        public float SpecificImpulse {
            get {
                var (thrust, massFlowRate) = Utils.Engines.Performance (InternalVehicle, fullThrottle: true);
                return (float)(massFlowRate > 0 ? thrust / (massFlowRate * Utils.Engines.G0) : 0);
            }
        }

        /// <summary>
        /// The vehicle's parts.
        /// </summary>
        [KRPCProperty]
        public IList<Part> Parts {
            get { return InternalVehicle.Parts.Parts.ToArray ().Select (part => new Part (part)).ToList (); }
        }

        /// <summary>
        /// The vehicle's parts with the given template id. See <see cref="Part.Name"/>.
        /// </summary>
        /// <param name="name">The template id.</param>
        [KRPCMethod]
        public IList<Part> PartsWithName (string name)
        {
            return Parts.Where (part => part.Name == name).ToList ();
        }

        /// <summary>
        /// The vehicle's crew seats.
        /// </summary>
        [KRPCProperty]
        public IList<Seat> Seats {
            get { return Parts.SelectMany (part => part.Seats).ToList (); }
        }

        /// <summary>
        /// The kittens in the vehicle's seats.
        /// </summary>
        [KRPCProperty]
        public IList<Kitten> Crew {
            get { return Seats.Select (seat => seat.Kitten).Where (kitten => kitten != null).ToList (); }
        }

        /// <summary>
        /// The number of crew seats in the vehicle.
        /// </summary>
        [KRPCProperty]
        public int CrewCapacity {
            get { return InternalVehicle.Crew.Length; }
        }

        /// <summary>
        /// Whether the player can fly the vehicle. A vehicle needs a control module, and a
        /// crewed vehicle with every kitten incapacitated also needs a probe core.
        /// </summary>
        /// <remarks>
        /// A probe also needs a signal while the game requires one. A client controls a vehicle
        /// without signal until it disconnects. See <see cref="ControlState"/>.
        /// </remarks>
        [KRPCProperty]
        public bool Controllable {
            get { return InternalVehicle.IsControllable; }
        }

        /// <summary>
        /// How much of the vehicle the player controls.
        /// </summary>
        /// <remarks>
        /// A probe without signal loses control while <see cref="KSA.SignalRequired"/> is true,
        /// down to <see cref="KSA.SignalLossControl"/>. Clients control a vehicle whatever its
        /// authority.
        /// </remarks>
        [KRPCProperty]
        public ControlAuthority ControlAuthority {
            get { return (ControlAuthority)InternalVehicle.Authority; }
        }

        /// <summary>
        /// The vehicle's signal to a ground station.
        /// </summary>
        [KRPCProperty]
        public Comms Comms {
            get { return new Comms (InternalVehicle); }
        }

        /// <summary>
        /// The mission planned for the vehicle, or <c>null</c> if it has none.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Mission Mission {
            get { return InternalVehicle.Parts.VehicleMission == null ? null : new Mission (this); }
        }

        /// <summary>
        /// The most urgent coming event of each kitten in the vehicle, most urgent first.
        /// </summary>
        /// <remarks>
        /// The order is the game's crew clock's: events within a day come first, the worst
        /// first. Empty while <see cref="KSA.LifeSupportEnabled"/> and
        /// <see cref="KSA.RadiationEnabled"/> are both false.
        /// </remarks>
        [KRPCProperty]
        public IList<CrewEvent> CrewEvents {
            get { return CrewEvent.Of (this); }
        }

        /// <summary>
        /// The most urgent of <see cref="CrewEvents"/>, or <c>null</c> if there is none.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public CrewEvent NextCrewEvent {
            get {
                var crewEvents = CrewEvent.Of (this);
                return crewEvents.Count == 0 ? null : crewEvents [0];
            }
        }

        /// <summary>
        /// Whether the vehicle has a control module, such as a capsule or a probe core.
        /// </summary>
        [KRPCProperty]
        public bool HasControlModule {
            get { return InternalVehicle.HasControlModule; }
        }

        static readonly Func<global::KSA.Vehicle, VehicleControl> control =
            Accessor.Getter<global::KSA.Vehicle, VehicleControl> ("_control");

        /// <summary>
        /// Whether the vehicle can be flown, or why not.
        /// </summary>
        /// <remarks>
        /// This is the reason the game gives when the vehicle does not respond to its controls.
        /// </remarks>
        [KRPCProperty]
        public ControlState ControlState {
            get {
                var v = InternalVehicle;
                if (!v.HasControlModule)
                    return ControlState.NoControlModule;
                if (v.IsControllable)
                    return ControlState.Controllable;
                switch (control (v)) {
                case VehicleControl.NoCrew:
                    return ControlState.NoCrew;
                case VehicleControl.CrewIncapacitated:
                    return ControlState.CrewIncapacitated;
                case VehicleControl.ProbeCoreUnpowered:
                    return ControlState.ProbeCoreUnpowered;
                case VehicleControl.ProbeCoreOff:
                    return ControlState.ProbeCoreOff;
                case VehicleControl.ProbeCoreFailed:
                    return ControlState.ProbeCoreFailed;
                case VehicleControl.ProbeCoreStormStandby:
                    return ControlState.ProbeCoreStormStandby;
                case VehicleControl.ProbeCoreRebooting:
                    return ControlState.ProbeCoreRebooting;
                // A control module that works, held by the signal rule
                case VehicleControl.Controllable:
                    return ControlState.NoSignal;
                default:
                    return ControlState.Controllable;
                }
            }
        }

        /// <summary>
        /// How long the supplies of the vehicle's worst habitat zone last its crew, or
        /// <c>null</c> if the vehicle has no habitats.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public LifeSupport LifeSupport {
            get { return InternalVehicle.Parts.Modules.Get<global::KSA.Habitat> ().IsEmpty ? null : new LifeSupport (this); }
        }

        /// <summary>
        /// The vehicle's habitat zones.
        /// </summary>
        [KRPCProperty]
        public IList<HabitatZone> HabitatZones {
            get {
                var zones = InternalVehicle.Parts.EnsureHabitatZones ().ToArray ();
                return zones.Select (zone => new HabitatZone (this, zone.Lead)).ToList ();
            }
        }

        /// <summary>
        /// The vehicle's habitats.
        /// </summary>
        [KRPCProperty]
        public IList<Habitat> Habitats {
            get { return Parts.SelectMany (part => part.Habitats).ToList (); }
        }

        /// <summary>
        /// The vehicle's engines.
        /// </summary>
        [KRPCProperty]
        public IList<Engine> Engines {
            get { return Parts.Select (part => part.Engine).Where (engine => engine != null).ToList (); }
        }

        /// <summary>
        /// The vehicle's RCS thrusters.
        /// </summary>
        [KRPCProperty]
        public IList<RCS> RCS {
            get { return Parts.Select (part => part.RCS).Where (rcs => rcs != null).ToList (); }
        }

        /// <summary>
        /// The vehicle's decouplers.
        /// </summary>
        [KRPCProperty]
        public IList<Decoupler> Decouplers {
            get { return Parts.Select (part => part.Decoupler).Where (decoupler => decoupler != null).ToList (); }
        }

        /// <summary>
        /// The vehicle's parachutes.
        /// </summary>
        [KRPCProperty]
        public IList<Parachute> Parachutes {
            get { return Parts.Select (part => part.Parachute).Where (parachute => parachute != null).ToList (); }
        }

        /// <summary>
        /// The vehicle's propellant tanks.
        /// </summary>
        [KRPCProperty]
        public IList<Tank> Tanks {
            get { return Parts.SelectMany (part => part.Tanks).ToList (); }
        }

        /// <summary>
        /// The destinations the vehicle is at, the most specific first.
        /// </summary>
        /// <remarks>
        /// The game checks a vehicle's destinations every few seconds.
        /// </remarks>
        [KRPCProperty]
        public IList<Destination> Destinations {
            get {
                var system = Universe.CurrentSystem;
                var ids = new List<string> ();
                system?.Arrivals.GetArrived (InternalVehicle, ids);
                var destinations = new List<global::KSA.Destination> ();
                DestinationHistory.HereNow (ids, destinations);
                return destinations.Select (destination => new Destination (destination.Id)).ToList ();
            }
        }

        /// <summary>
        /// The destinations the vehicle visited first, the latest first.
        /// </summary>
        [KRPCProperty]
        public IList<Destination> Firsts {
            get { return Destination.FirstsOf (InternalVehicle.Id); }
        }

        /// <summary>
        /// The transfer of propellant between the vehicle's tanks, or of charge between its
        /// batteries.
        /// </summary>
        [KRPCProperty]
        public ResourceTransfer ResourceTransfer {
            get { return new ResourceTransfer (InternalVehicle); }
        }

        /// <summary>
        /// The vehicle's fuel links.
        /// </summary>
        [KRPCProperty]
        public IList<FuelLink> FuelLinks {
            get { return InternalVehicle.Parts.FuelLinks.Links.ToArray ().Select (link => new FuelLink (link)).ToList (); }
        }

        /// <summary>
        /// The vehicle's batteries.
        /// </summary>
        [KRPCProperty]
        public IList<Battery> Batteries {
            get { return Parts.SelectMany (part => part.Batteries).ToList (); }
        }

        /// <summary>
        /// The vehicle's solar panels.
        /// </summary>
        [KRPCProperty]
        public IList<SolarPanel> SolarPanels {
            get { return Parts.SelectMany (part => part.SolarPanels).ToList (); }
        }

        /// <summary>
        /// The vehicle's generators.
        /// </summary>
        [KRPCProperty]
        public IList<Generator> Generators {
            get { return Parts.SelectMany (part => part.Generators).ToList (); }
        }

        /// <summary>
        /// The vehicle's antennas.
        /// </summary>
        [KRPCProperty]
        public IList<Antenna> Antennas {
            get { return Parts.SelectMany (part => part.Antennas).ToList (); }
        }

        /// <summary>
        /// The vehicle's power consumers.
        /// </summary>
        [KRPCProperty]
        public IList<PowerConsumer> PowerConsumers {
            get { return Parts.SelectMany (part => part.PowerConsumers).ToList (); }
        }

        /// <summary>
        /// The avionics of the vehicle's probe cores.
        /// </summary>
        [KRPCProperty]
        public IList<Avionics> Avionics {
            get { return Parts.Select (part => part.Avionics).Where (avionics => avionics != null).ToList (); }
        }

        /// <summary>
        /// The vehicle's lights.
        /// </summary>
        [KRPCProperty]
        public IList<Light> Lights {
            get { return Parts.SelectMany (part => part.Lights).ToList (); }
        }

        /// <summary>
        /// The vehicle's deployable sections.
        /// </summary>
        [KRPCProperty]
        public IList<Deployable> Deployables {
            get { return Parts.SelectMany (part => part.Deployables).ToList (); }
        }

        /// <summary>
        /// The vehicle's magnetic scoops.
        /// </summary>
        [KRPCProperty]
        public IList<MagneticScoop> MagneticScoops {
            get { return Parts.SelectMany (part => part.MagneticScoops).ToList (); }
        }

        /// <summary>
        /// The energy stored in the vehicle's batteries, in joules.
        /// </summary>
        [KRPCProperty]
        public float StoredEnergy {
            get { return Batteries.Sum (battery => battery.StoredEnergy); }
        }

        /// <summary>
        /// The energy the vehicle's batteries can store, in joules.
        /// </summary>
        [KRPCProperty]
        public float EnergyCapacity {
            get { return Batteries.Sum (battery => battery.EnergyCapacity); }
        }

        /// <summary>
        /// The power produced by the vehicle's solar panels and generators, less the power its
        /// parts use, in watts.
        /// </summary>
        [KRPCProperty]
        public float NetPower {
            get {
                return SolarPanels.Sum (panel => panel.Power) + Generators.Sum (generator => generator.Power) -
                    PowerConsumers.Sum (consumer => consumer.Power);
            }
        }

        /// <summary>
        /// The vehicle's docking ports.
        /// </summary>
        [KRPCProperty]
        public IList<DockingPort> DockingPorts {
            get { return Parts.Select (part => part.DockingPort).Where (port => port != null).ToList (); }
        }

        /// <summary>
        /// The vehicle's root part, which the other parts are attached to.
        /// </summary>
        [KRPCProperty]
        public Part RootPart {
            get { return new Part (InternalVehicle.Parts.Root); }
        }

        /// <summary>
        /// The resources the vehicle holds, one for each substance, totaled over its parts.
        /// </summary>
        [KRPCProperty]
        public IList<Resource> Resources {
            get { return Resource.Of (InternalVehicle, null); }
        }

        /// <summary>
        /// The change in velocity of all the vehicle's sequences, in meters per second.
        /// </summary>
        [KRPCProperty]
        public float DeltaV {
            get { return Utils.Sequences.TotalDeltaV (InternalVehicle); }
        }

        /// <summary>
        /// The vehicle's sequences, in activation order.
        /// </summary>
        [KRPCProperty]
        public IList<Sequence> Sequences {
            get {
                var v = InternalVehicle;
                return Utils.Sequences.Numbers (v).Select (number => new Sequence (v, number)).ToList ();
            }
        }

        /// <summary>
        /// The vehicle targeted by this vehicle, or <c>null</c>. Setting it replaces the
        /// target, and <c>null</c> clears it.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Vehicle TargetVehicle {
            get {
                var target = InternalVehicle.Target as global::KSA.Vehicle;
                return target == null || target is KittenEva ? null : new Vehicle (target);
            }
            set {
                var v = InternalVehicle;
                if (value != null && ReferenceEquals (value.InternalVehicle, v))
                    throw new ArgumentException ("A vehicle cannot target itself");
                v.SetTarget (value?.InternalVehicle);
            }
        }

        /// <summary>
        /// The body targeted by this vehicle, or <c>null</c>. Setting it replaces the target,
        /// and <c>null</c> clears it.
        /// </summary>
        /// <remarks>
        /// Setting a body that orbits nothing, such as the star, throws an exception.
        /// </remarks>
        [KRPCProperty (Nullable = true)]
        public Body TargetBody {
            get {
                var target = InternalVehicle.Target as IParentBody;
                return target == null ? null : new Body (target);
            }
            set {
                var v = InternalVehicle;
                if (value == null) {
                    v.SetTarget (null);
                    return;
                }
                if (value.InternalBody is not IOrbiter orbiter)
                    throw new ArgumentException ("The body cannot be targeted");
                v.SetTarget (orbiter);
            }
        }

        /// <summary>
        /// The part targeted by this vehicle, on the vehicle in <see cref="TargetVehicle"/>,
        /// or <c>null</c>. Setting it targets the part and its vehicle, and <c>null</c> clears
        /// the target.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Part TargetPart {
            get {
                var v = InternalVehicle;
                var part = v.TargetPart;
                return part == null || v.Target is not global::KSA.Vehicle ? null : new Part (part);
            }
            set {
                var v = InternalVehicle;
                if (value == null) {
                    v.SetTarget (null);
                    return;
                }
                var target = value.InternalVehicle;
                if (ReferenceEquals (target, v))
                    throw new ArgumentException ("A vehicle cannot target its own part");
                v.SetTarget (target, value.InternalPart);
            }
        }

        /// <summary>
        /// Whether the vehicle is debris, such as a spent stage.
        /// </summary>
        [KRPCProperty]
        public bool IsDebris {
            get { return InternalVehicle.IsDebris; }
        }

        /// <summary>
        /// The highest smoothed g-load on the vehicle during the last physics step, as a
        /// multiple of standard gravity. Zero while the vehicle is <see cref="OnRails"/>.
        /// </summary>
        [KRPCProperty]
        public float PeakGLoad {
            get { return (float)InternalVehicle.StructuralLoad.PeakGLoad; }
        }

        /// <summary>
        /// The g-load the vehicle can take before it breaks up, as a multiple of standard
        /// gravity. Zero while the vehicle is <see cref="OnRails"/>.
        /// </summary>
        [KRPCProperty]
        public float MaxGLoad {
            get { return (float)InternalVehicle.StructuralLoad.MaxGLoad; }
        }

        /// <summary>
        /// The highest dynamic pressure on the vehicle during the last physics step, in
        /// pascals. In the sea, this is the dynamic pressure of the water. Zero while the
        /// vehicle is <see cref="OnRails"/>.
        /// </summary>
        [KRPCProperty]
        public float PeakDynamicPressure {
            get { return (float)InternalVehicle.StructuralLoad.PeakDynamicPressure; }
        }

        /// <summary>
        /// The dynamic pressure the vehicle can take before it breaks up, in pascals. Zero
        /// while the vehicle is <see cref="OnRails"/>.
        /// </summary>
        [KRPCProperty]
        public float MaxDynamicPressure {
            get { return (float)InternalVehicle.StructuralLoad.MaxDynamicPressure; }
        }

        /// <summary>
        /// The vehicle's planned burns, in time order.
        /// </summary>
        [KRPCProperty]
        public IList<Burn> Burns {
            get {
                var v = InternalVehicle;
                var plan = v.BurnPlan;
                var result = new List<Burn> ();
                for (var i = 0; i < plan.BurnCount; i++) {
                    if (plan.TryGetBurn (i, out var burn) && !burn.ParentDepartureBurn)
                        result.Add (new Burn (v, burn));
                }
                return result;
            }
        }

        /// <summary>
        /// Plan a burn, and add it to the vehicle's burn plan.
        /// </summary>
        /// <param name="ut">Universal time of the burn, in seconds.</param>
        /// <param name="prograde">Change in velocity in the prograde direction, in meters per
        /// second.</param>
        /// <param name="normal">Change in velocity along the orbit normal, in meters per
        /// second.</param>
        /// <param name="radial">Change in velocity radially outward, in meters per second.</param>
        /// <returns>The burn.</returns>
        /// <remarks>
        /// Returns once the flight computer has timed the burn, if it is the next one. Throws
        /// an exception if the time is in the past, or beyond the vehicle's predicted
        /// trajectory.
        /// </remarks>
        [KRPCMethod]
        public Operation<Burn> AddBurn (double ut, float prograde = 0, float normal = 0, float radial = 0)
        {
            var v = InternalVehicle;
            if (!double.IsFinite (prograde) || !double.IsFinite (normal) || !double.IsFinite (radial))
                throw new ArgumentException ("The change in velocity is not finite");
            if (!(ut > Universe.GetElapsedSeconds ()))
                throw new ArgumentException ("The time of the burn is not in the future");
            var time = new UniverseTime (ut);
            var patch = v.FlightPlan.TryFindPatch (time)
                ?? throw new ArgumentException ("The time of the burn is beyond the predicted trajectory");
            var burn = global::KSA.Burn.Create (patch.Orbit.GetPointAt (time), ut, new double3 (prograde, normal, radial), patch, v);
            v.FlightComputer.AddBurn (burn);
            // The flight computer times the next burn in its solver step. We wait for that, so the
            // ignition time is known on return, unless the game is paused
            return Operation.Of<Burn> (Waits.Returning (
                Waits.Until (() => Universe.IsPaused () || new Burn (v, burn).IsTimed),
                () => new Burn (v, burn)));
        }

        /// <summary>
        /// The current orbit of the vehicle.
        /// </summary>
        [KRPCProperty]
        public Orbit Orbit {
            get { return new Orbit (InternalVehicle); }
        }

        /// <summary>
        /// Flight telemetry for the vehicle, relative to the surface of the body it orbits.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public Flight Flight {
            get { return new Flight (InternalVehicle); }
        }

        /// <summary>
        /// The controls of the vehicle.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public Control Control {
            get { return new Control (InternalVehicle); }
        }

        /// <summary>
        /// The auto-pilot of the vehicle.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public AutoPilot AutoPilot {
            get { return new AutoPilot (InternalVehicle); }
        }

        /// <summary>
        /// The reference frame fixed to the vehicle, with its origin at the vehicle's position.
        /// The x axis points forward, the y axis to the right and the z axis down, relative to
        /// the vehicle's control point.
        /// </summary>
        [KRPCProperty]
        public ReferenceFrame ReferenceFrame {
            get { return new ReferenceFrame (ReferenceFrame.Kind.Vehicle, InternalVehicle); }
        }

        /// <summary>
        /// The reference frame with its origin at the vehicle's position, and axes aligned with
        /// the surface below it. The x axis points east, the y axis north and the z axis up.
        /// The frame rotates with the body.
        /// </summary>
        [KRPCProperty]
        public ReferenceFrame SurfaceReferenceFrame {
            get { return new ReferenceFrame (ReferenceFrame.Kind.VehicleSurface, InternalVehicle); }
        }

        /// <summary>
        /// The reference frame with its origin at the vehicle's position, and axes aligned with
        /// its orbit. The x axis points prograde, the y axis along the orbit normal and the z
        /// axis radially outward, perpendicular to the x axis.
        /// </summary>
        [KRPCProperty]
        public ReferenceFrame OrbitalReferenceFrame {
            get { return new ReferenceFrame (ReferenceFrame.Kind.VehicleOrbital, InternalVehicle); }
        }

        /// <summary>
        /// The position of the vehicle, in meters.
        /// </summary>
        /// <param name="referenceFrame">The reference frame of the position.</param>
        [KRPCMethod]
        public Tuple<double, double, double> Position (ReferenceFrame referenceFrame)
        {
            return Vectors.ToTuple (referenceFrame.PositionFromEcl (InternalVehicle.GetPositionEcl ()));
        }

        /// <summary>
        /// The velocity of the vehicle, in meters per second.
        /// </summary>
        /// <param name="referenceFrame">The reference frame of the velocity.</param>
        [KRPCMethod]
        public Tuple<double, double, double> Velocity (ReferenceFrame referenceFrame)
        {
            var v = InternalVehicle;
            return Vectors.ToTuple (referenceFrame.VelocityFromEcl (v.GetPositionEcl (), v.GetVelocityEcl ()));
        }

        /// <summary>
        /// The unit vector in which the vehicle points, the x axis of
        /// <see cref="ReferenceFrame"/>.
        /// </summary>
        /// <param name="referenceFrame">The reference frame of the direction.</param>
        [KRPCMethod]
        public Tuple<double, double, double> Direction (ReferenceFrame referenceFrame)
        {
            var forward = double3.UnitX.Transform (InternalVehicle.GetHelm2Cce ());
            return Vectors.ToTuple (referenceFrame.DirectionFromEcl (forward));
        }

        /// <summary>
        /// The rotation of <see cref="ReferenceFrame"/> relative to the given frame.
        /// </summary>
        /// <param name="referenceFrame">The reference frame of the rotation.</param>
        [KRPCMethod]
        public Tuple<double, double, double, double> Rotation (ReferenceFrame referenceFrame)
        {
            return Vectors.ToTuple (referenceFrame.RotationFromEcl (InternalVehicle.GetHelm2Cce ()));
        }

        /// <summary>
        /// The angular velocity of the vehicle, in radians per second. The vector points along
        /// the axis of rotation, and its length is the rate of rotation.
        /// </summary>
        /// <param name="referenceFrame">The reference frame of the angular velocity.</param>
        [KRPCMethod]
        public Tuple<double, double, double> AngularVelocity (ReferenceFrame referenceFrame)
        {
            return Vectors.ToTuple (referenceFrame.AngularVelocityFromEcl (Vectors.AngularVelocityEcl (InternalVehicle)));
        }
    }
}
