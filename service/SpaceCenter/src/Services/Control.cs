using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.SpaceCenter.ExternalAPI;
using KRPC.Utils;
using KSP.UI.Screens;

namespace KRPC.SpaceCenter.Services
{
    /// <summary>
    /// Used to manipulate the controls of a vessel. This includes adjusting the
    /// throttle, enabling/disabling systems such as SAS and RCS, or altering the
    /// direction in which the vessel is pointing.
    /// Obtained by calling <see cref="Vessel.Control"/>.
    /// </summary>
    /// <remarks>
    /// Control inputs (pitch, yaw, roll, translation, wheel throttle, wheel steering
    /// and the custom axes) are zeroed when all clients that have set one or more of
    /// these inputs are no longer connected. The throttle is an exception: it keeps
    /// its value when clients disconnect.
    ///
    /// A kerbal on EVA is a vessel, and is driven by these same controls. The
    /// translation inputs move it: <see cref="Forward"/> and <see cref="Right"/> walk
    /// it about, relative to the direction it is facing, and all three translate its
    /// jetpack once that is deployed. Walking is not throttled by the size of the
    /// input, only started by it. The rotation inputs turn it, at a rate proportional
    /// to the input: <see cref="Yaw"/> steers it as it walks, and all three turn its
    /// jetpack. Turning the jetpack releases the kerbal from the orientation it was
    /// holding; it stops and holds its new orientation once the input returns to zero.
    /// <see cref="RCS"/> deploys and stows the jetpack and <see cref="Lights"/>
    /// switches the helmet lamp. The remaining controls do nothing for a kerbal.
    /// A kerbal is also sent out and brought back in from here: with
    /// <see cref="CrewMember.EVA"/> and <see cref="Board"/>, and
    /// <see cref="GrabLadder"/> and <see cref="ReleaseLadder"/> for the ladders it
    /// passes on the way.
    /// </remarks>
    [KRPCClass (Service = "SpaceCenter", GameScene = GameScene.Flight)]
    public class Control : Equatable<Control>, IGameObjectState
    {
        readonly Guid vesselId;
        readonly Parts.Parts parts;

        internal Control (global::Vessel vessel)
        {
            vesselId = vessel.id;
            parts = new Vessel (vessel).Parts;
        }

        /// <summary>
        /// The state of the vessel this belongs to.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return FlightGlobalsExtensions.VesselState (vesselId); }
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (Control other)
        {
            return !ReferenceEquals (other, null) && vesselId == other.vesselId;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return vesselId.GetHashCode ();
        }

        /// <summary>
        /// The KSP vessel.
        /// </summary>
        public global::Vessel InternalVessel {
            get { return FlightGlobalsExtensions.GetVesselById (vesselId); }
        }

        /// <summary>
        /// The control state of the vessel.
        /// </summary>
        [KRPCProperty]
        public ControlState State {
            get { return InternalVessel.CurrentControlLevel.ToControlState (); }
        }

        /// <summary>
        /// The source of the vessels control, for example by a kerbal or a probe core.
        /// </summary>
        [KRPCProperty]
        public ControlSource Source {
            get {
                var vessel = InternalVessel;
                return vessel.CurrentControlLevel.ToControlSource (vessel);
            }
        }

        /// <summary>
        /// The state of SAS.
        /// </summary>
        /// <remarks>
        /// Equivalent to <see cref="AutoPilot.SAS"/>.
        /// Throws an exception if set to <c>true</c> while the auto-pilot is engaged, as the
        /// auto-pilot holds SAS off for as long as it is flying the vessel.
        /// </remarks>
        [KRPCProperty]
        public bool SAS {
            get { return AutoPilot.GetSAS (InternalVessel); }
            set { AutoPilot.SetSAS (InternalVessel, value); }
        }

        /// <summary>
        /// The current <see cref="SASMode"/>.
        /// These modes are equivalent to the mode buttons to
        /// the left of the navball that appear when SAS is enabled.
        /// </summary>
        /// <remarks>
        /// Equivalent to <see cref="AutoPilot.SASMode"/>.
        /// Throws an exception if set to a mode not in <see cref="AvailableSASModes"/>.
        /// </remarks>
        [KRPCProperty]
        public SASMode SASMode {
            get { return AutoPilot.GetSASMode (InternalVessel); }
            set { AutoPilot.SetSASMode (InternalVessel, value); }
        }

        /// <summary>
        /// The SAS modes that <see cref="SASMode"/> can be set to.
        /// </summary>
        /// <remarks>
        /// Equivalent to <see cref="AutoPilot.AvailableSASModes"/>. The modes depend on the SAS
        /// level of the vessel's pilot or probe core, the navball speed mode, and whether
        /// there is a target and a maneuver node.
        /// </remarks>
        [KRPCProperty]
        public HashSet<SASMode> AvailableSASModes {
            get { return AutoPilot.GetAvailableSASModes (InternalVessel); }
        }

        /// <summary>
        /// The current <see cref="SpeedMode"/> of the navball.
        /// This is the mode displayed next to the speed at the top of the navball.
        /// </summary>
        [KRPCProperty]
        public SpeedMode SpeedMode {
            get { return GlobalSpeedMode; }
            set { FlightGlobals.SetSpeedMode (value.FromSpeedMode ()); }
        }

        [KRPCProperty]
        internal static SpeedMode GlobalSpeedMode {
            get { return FlightGlobals.speedDisplayMode.ToSpeedMode (); }
        }

        /// <summary>
        /// The state of RCS.
        /// </summary>
        /// <remarks>
        /// For a kerbal on EVA this is whether its jetpack is deployed. Deploying it
        /// requires the kerbal to have one and to be the active vessel; otherwise
        /// setting this does nothing.
        /// </remarks>
        [KRPCProperty]
        public bool RCS {
            get {
                var eva = InternalVessel.evaController;
                if (eva != null)
                    return eva.JetpackDeployed;
                return InternalVessel.ActionGroups.groups [BaseAction.GetGroupIndex (KSPActionGroup.RCS)];
            }
            set {
                var vessel = InternalVessel;
                var eva = vessel.evaController;
                if (eva != null) {
                    if (eva.JetpackDeployed != value)
                        eva.ToggleJetpack ();
                    return;
                }
                vessel.ActionGroups.SetGroup (KSPActionGroup.RCS, value);
            }
        }

        /// <summary>
        /// Returns whether all reactive wheels on the vessel are active,
        /// and sets the active state of all reaction wheels.
        /// See <see cref="Parts.ReactionWheel.Active"/>.
        /// </summary>
        [KRPCProperty]
        public bool ReactionWheels {
            get { return parts.ReactionWheels.All (part => part.Active); }
            set {
                foreach (var part in parts.ReactionWheels)
                    part.Active = value;
            }
        }

        /// <summary>
        /// Returns whether all gimballed engines on the vessel have gimbal enabled,
        /// and sets the gimbal enabled state of all gimballed engines.
        /// See <see cref="Parts.Engine.GimbalLocked"/>.
        /// </summary>
        [KRPCProperty]
        public bool EngineGimbals {
            get { return parts.Engines.Where (e => e.Gimballed).All (e => !e.GimbalLocked); }
            set {
                foreach (var e in parts.Engines.Where (e => e.Gimballed))
                    e.GimbalLocked = !value;
            }
        }

        /// <summary>
        /// Returns whether all engines with a thrust reverser on the vessel have
        /// their thrust reverser engaged, and sets the thrust reverser state of all
        /// such engines.
        /// See <see cref="Parts.Engine.ThrustReversed"/>.
        /// </summary>
        [KRPCProperty]
        public bool ThrustReversers {
            get { return parts.Engines.Where (e => e.CanReverseThrust).All (e => e.ThrustReversed); }
            set {
                foreach (var e in parts.Engines.Where (e => e.CanReverseThrust))
                    e.ThrustReversed = value;
            }
        }

        /// <summary>
        /// Returns whether all control surfaces on the vessel have pitch, yaw and roll enabled,
        /// and sets the pitch, yaw and roll enabled state of all control surfaces.
        /// See <see cref="Parts.ControlSurface.PitchEnabled"/>,
        /// <see cref="Parts.ControlSurface.YawEnabled"/> and
        /// <see cref="Parts.ControlSurface.RollEnabled"/>.
        /// </summary>
        [KRPCProperty]
        public bool AeroSurfaces {
            get { return parts.ControlSurfaces.All (s => s.PitchEnabled && s.YawEnabled && s.RollEnabled); }
            set {
                foreach (var s in parts.ControlSurfaces) {
                    s.PitchEnabled = value;
                    s.YawEnabled = value;
                    s.RollEnabled = value;
                }
            }
        }

        /// <summary>
        /// The state of the landing gear/legs.
        /// </summary>
        [KRPCProperty]
        public bool Gear {
            get { return InternalVessel.ActionGroups.groups [BaseAction.GetGroupIndex (KSPActionGroup.Gear)]; }
            set { InternalVessel.ActionGroups.SetGroup (KSPActionGroup.Gear, value); }
        }

        /// <summary>
        /// Deploy or retract all wheels of the given type.
        /// </summary>
        void DeployWheels(WheelType wheelType, bool state)
        {
            foreach (var part in InternalVessel.parts)
            {
                foreach (var deployment in part.FindModulesImplementing<ModuleWheels.ModuleWheelDeployment>())
                {
                    var gear = part.Modules[deployment.baseModuleIndex] as ModuleWheelBase;
                    if (gear != null && gear.wheelType == wheelType)
                    {
                        deployment.ActionToggle(new KSPActionParam(0, state ? KSPActionType.Activate : KSPActionType.Deactivate));
                    }
                }
            }

        }

        /// <summary>
        /// Returns whether all landing legs on the vessel are deployed,
        /// and sets the deployment state of all landing legs.
        /// Does not include wheels (for example landing gear).
        /// See <see cref="Parts.DeployablePart.Deployed"/>.
        /// </summary>
        [KRPCProperty]
        public bool Legs {
            get { return parts.Legs.All (part => part.Deployed); }
            set { DeployWheels(WheelType.LEG, value); }
        }

        /// <summary>
        /// Returns whether all wheels on the vessel are deployed,
        /// and sets the deployment state of all wheels.
        /// Does not include landing legs.
        /// See <see cref="Parts.DeployablePart.Deployed"/>.
        /// </summary>
        [KRPCProperty]
        public bool Wheels {
            get { return parts.Wheels.All (part => part.Deployed); }
            set {
                DeployWheels(WheelType.FREE, value);
                DeployWheels(WheelType.MOTORIZED, value);
            }
        }

        /// <summary>
        /// The state of the lights.
        /// </summary>
        /// <remarks>
        /// For a kerbal on EVA this is its helmet lamp. Switching it requires the
        /// kerbal to be the active vessel; otherwise setting this does nothing.
        /// </remarks>
        [KRPCProperty]
        public bool Lights {
            get {
                var eva = InternalVessel.evaController;
                if (eva != null)
                    return eva.lampOn;
                return InternalVessel.ActionGroups.groups [BaseAction.GetGroupIndex (KSPActionGroup.Light)];
            }
            set {
                var vessel = InternalVessel;
                var eva = vessel.evaController;
                if (eva != null) {
                    if (eva.lampOn != value)
                        eva.ToggleLamp ();
                    return;
                }
                vessel.ActionGroups.SetGroup (KSPActionGroup.Light, value);
            }
        }

        /// <summary>
        /// The state of the wheel brakes.
        /// </summary>
        [KRPCProperty]
        public bool Brakes {
            get { return InternalVessel.ActionGroups.groups [BaseAction.GetGroupIndex (KSPActionGroup.Brakes)]; }
            set { InternalVessel.ActionGroups.SetGroup (KSPActionGroup.Brakes, value); }
        }

        /// <summary>
        /// Returns whether all antennas on the vessel are deployed,
        /// and sets the deployment state of all antennas.
        /// See <see cref="Parts.DeployablePart.Deployed"/>.
        /// </summary>
        [KRPCProperty]
        public bool Antennas {
            get { return parts.Antennas.All (part => part.Deployed); }
            set {
                foreach (var part in parts.Antennas)
                    if (part.Deployable)
                            part.Deployed = value;
            }
        }

        /// <summary>
        /// Returns whether any of the cargo bays on the vessel are open,
        /// and sets the open state of all cargo bays.
        /// See <see cref="Parts.CargoBay.Open"/>.
        /// </summary>
        [KRPCProperty]
        public bool CargoBays {
            get { return parts.CargoBays.Any (part => part.Open); }
            set {
                foreach (var part in parts.CargoBays)
                    part.Open = value;
            }
        }

        /// <summary>
        /// Returns whether all of the air intakes on the vessel are open,
        /// and sets the open state of all air intakes.
        /// See <see cref="Parts.Intake.Open"/>.
        /// </summary>
        [KRPCProperty]
        public bool Intakes {
            get { return parts.Intakes.All (part => part.Open); }
            set {
                foreach (var part in parts.Intakes)
                    part.Open = value;
            }
        }

        /// <summary>
        /// Returns whether all parachutes on the vessel are deployed,
        /// and sets the deployment state of all parachutes.
        /// Cannot be set to <c>false</c>.
        /// See <see cref="Parts.Parachute.Deployed"/>.
        /// </summary>
        [KRPCProperty]
        public bool Parachutes {
            get { return parts.Parachutes.All (part => part.Deployed); }
            set {
                if (!value)
                    throw new ArgumentException ("Cannot 'un-deploy' parachutes", nameof (Parachutes));
                foreach (var part in parts.Parachutes)
                    part.Deploy ();
            }
        }

        /// <summary>
        /// Returns whether all radiators on the vessel are deployed,
        /// and sets the deployment state of all radiators.
        /// See <see cref="Parts.DeployablePart.Deployed"/>.
        /// </summary>
        [KRPCProperty]
        public bool Radiators {
            get { return parts.Radiators.All (part => part.Deployed); }
            set {
                foreach (var part in parts.Radiators)
                    if (part.Deployable)
                            part.Deployed = value;
            }
        }

        /// <summary>
        /// Returns whether all of the resource harvesters on the vessel are deployed,
        /// and sets the deployment state of all resource harvesters.
        /// See <see cref="Parts.ResourceHarvester.Deployed"/>.
        /// </summary>
        [KRPCProperty]
        public bool ResourceHarvesters {
            get { return parts.ResourceHarvesters.All (part => part.Deployed); }
            set {
                foreach (var part in parts.ResourceHarvesters)
                    part.Deployed = value;
            }
        }

        /// <summary>
        /// Returns whether any of the resource harvesters on the vessel are active,
        /// and sets the active state of all resource harvesters.
        /// See <see cref="Parts.ResourceHarvester.Active"/>.
        /// </summary>
        [KRPCProperty]
        public bool ResourceHarvestersActive {
            get { return parts.ResourceHarvesters.Any (part => part.Active); }
            set {
                foreach (var part in parts.ResourceHarvesters)
                    part.Active = value;
            }
        }

        /// <summary>
        /// Returns whether all solar panels on the vessel are deployed,
        /// and sets the deployment state of all solar panels.
        /// See <see cref="Parts.DeployablePart.Deployed"/>.
        /// </summary>
        [KRPCProperty]
        public bool SolarPanels {
            get { return parts.SolarPanels.All (part => part.Deployed); }
            set {
                foreach (var part in parts.SolarPanels)
                    if (part.Deployable)
                        part.Deployed = value;
            }
        }

        /// <summary>
        /// The state of the abort action group.
        /// </summary>
        [KRPCProperty]
        public bool Abort {
            get { return InternalVessel.ActionGroups.groups [BaseAction.GetGroupIndex (KSPActionGroup.Abort)]; }
            set { InternalVessel.ActionGroups.SetGroup (KSPActionGroup.Abort, value); }
        }

        /// <summary>
        /// The state of the throttle. A value between 0 and 1.
        /// Unlike the other control inputs, the throttle is not zeroed when the
        /// clients that set it disconnect.
        /// </summary>
        /// <remarks>
        /// The getter returns the input currently applied to the vessel, which
        /// combines the input set by kRPC with any keyboard, SAS and trim input.
        /// It refreshes one physics tick after a set, so a read immediately after
        /// a set returns the previously applied value rather than the value just set.
        /// </remarks>
        [KRPCProperty]
        public float Throttle {
            get { return PilotAddon.Get (InternalVessel).Throttle; }
            set { PilotAddon.Set (InternalVessel).Throttle = value; }
        }

        /// <summary>
        /// Sets the behavior of the pitch, yaw, roll and translation control inputs.
        /// When set to additive, these inputs are added to the vessels current inputs.
        /// This mode is the default.
        /// When set to override, these inputs (if non-zero) override the vessels inputs.
        /// This mode prevents keyboard control, or SAS, from interfering with the controls when
        /// they are set.
        /// </summary>
        [KRPCProperty]
        public ControlInputMode InputMode {
            get { return PilotAddon.Set (InternalVessel).InputMode; }
            set { PilotAddon.Set (InternalVessel).InputMode = value; }
        }

        /// <summary>
        /// The state of the pitch control.
        /// A value between -1 and 1.
        /// Equivalent to the w and s keys.
        /// </summary>
        /// <remarks>
        /// The getter returns the input currently applied to the vessel, which
        /// combines the input set by kRPC with any keyboard, SAS and trim input.
        /// It refreshes one physics tick after a set, so a read immediately after
        /// a set returns the previously applied value rather than the value just set.
        /// </remarks>
        [KRPCProperty]
        public float Pitch {
            get { return PilotAddon.Get (InternalVessel).Pitch; }
            set { PilotAddon.Set (InternalVessel).Pitch = value; }
        }

        /// <summary>
        /// The state of the yaw control.
        /// A value between -1 and 1.
        /// Equivalent to the a and d keys.
        /// </summary>
        /// <remarks>
        /// The getter returns the input currently applied to the vessel, which
        /// combines the input set by kRPC with any keyboard, SAS and trim input.
        /// It refreshes one physics tick after a set, so a read immediately after
        /// a set returns the previously applied value rather than the value just set.
        /// </remarks>
        [KRPCProperty]
        public float Yaw {
            get { return PilotAddon.Get (InternalVessel).Yaw; }
            set { PilotAddon.Set (InternalVessel).Yaw = value; }
        }

        /// <summary>
        /// The state of the roll control.
        /// A value between -1 and 1.
        /// Equivalent to the q and e keys.
        /// </summary>
        /// <remarks>
        /// The getter returns the input currently applied to the vessel, which
        /// combines the input set by kRPC with any keyboard, SAS and trim input.
        /// It refreshes one physics tick after a set, so a read immediately after
        /// a set returns the previously applied value rather than the value just set.
        /// </remarks>
        [KRPCProperty]
        public float Roll {
            get { return PilotAddon.Get (InternalVessel).Roll; }
            set { PilotAddon.Set (InternalVessel).Roll = value; }
        }

        /// <summary>
        /// The state of the pitch trim.
        /// A value between -1 and 1.
        /// Equivalent to the Alt+W and Alt+S keys.
        /// This is a persistent trim that remains latched until changed or reset,
        /// and can only be accessed for the active vessel.
        /// Unlike the pitch, yaw and roll control inputs, the trim is not cleared
        /// when clients disconnect.
        /// </summary>
        [KRPCProperty]
        public float PitchTrim {
            get { CheckActiveVessel (); return FlightInputHandler.state.pitchTrim; }
            set { CheckActiveVessel (); FlightInputHandler.state.pitchTrim = value.Clamp (-1f, 1f); }
        }

        /// <summary>
        /// The state of the yaw trim.
        /// A value between -1 and 1.
        /// Equivalent to the Alt+A and Alt+D keys.
        /// This is a persistent trim that remains latched until changed or reset,
        /// and can only be accessed for the active vessel.
        /// Unlike the pitch, yaw and roll control inputs, the trim is not cleared
        /// when clients disconnect.
        /// </summary>
        [KRPCProperty]
        public float YawTrim {
            get { CheckActiveVessel (); return FlightInputHandler.state.yawTrim; }
            set { CheckActiveVessel (); FlightInputHandler.state.yawTrim = value.Clamp (-1f, 1f); }
        }

        /// <summary>
        /// The state of the roll trim.
        /// A value between -1 and 1.
        /// Equivalent to the Alt+Q and Alt+E keys.
        /// This is a persistent trim that remains latched until changed or reset,
        /// and can only be accessed for the active vessel.
        /// Unlike the pitch, yaw and roll control inputs, the trim is not cleared
        /// when clients disconnect.
        /// </summary>
        [KRPCProperty]
        public float RollTrim {
            get { CheckActiveVessel (); return FlightInputHandler.state.rollTrim; }
            set { CheckActiveVessel (); FlightInputHandler.state.rollTrim = value.Clamp (-1f, 1f); }
        }

        /// <summary>
        /// Whether precision control mode is enabled.
        /// Equivalent to the Caps Lock key.
        /// This is a game setting rather than a vessel setting,
        /// and can only be accessed for the active vessel.
        /// Unlike the pitch, yaw and roll control inputs, precision mode is not cleared
        /// when clients disconnect.
        /// </summary>
        /// <remarks>
        /// Precision mode weakens the RCS thrust that the control inputs produce. A block
        /// driven by <see cref="Parts.RCS.InputOverride"/> is exempt.
        /// </remarks>
        [KRPCProperty]
        public bool PrecisionMode {
            get {
                CheckActiveVessel ();
                var handler = FlightInputHandler.fetch;
                return handler != null && handler.precisionMode;
            }
            set {
                CheckActiveVessel ();
                var handler = FlightInputHandler.fetch;
                if (handler == null || handler.precisionMode == value)
                    return;
                handler.precisionMode = value;
                // The nav-ball control gauges recolor off this event, which the game fires
                // when the keybinding toggles the flag
                GameEvents.Input.OnPrecisionModeToggle.Fire (value);
            }
        }

        /// <summary>
        /// The state of the forward translational control.
        /// A value between -1 and 1.
        /// Equivalent to the h and n keys.
        /// </summary>
        /// <remarks>
        /// The getter returns the input currently applied to the vessel, which
        /// combines the input set by kRPC with any keyboard, SAS and trim input.
        /// It refreshes one physics tick after a set, so a read immediately after
        /// a set returns the previously applied value rather than the value just set.
        /// </remarks>
        [KRPCProperty]
        public float Forward {
            get { return PilotAddon.Get (InternalVessel).Forward; }
            set { PilotAddon.Set (InternalVessel).Forward = value; }
        }

        /// <summary>
        /// The state of the up translational control.
        /// A value between -1 and 1.
        /// Equivalent to the i and k keys.
        /// </summary>
        /// <remarks>
        /// The getter returns the input currently applied to the vessel, which
        /// combines the input set by kRPC with any keyboard, SAS and trim input.
        /// It refreshes one physics tick after a set, so a read immediately after
        /// a set returns the previously applied value rather than the value just set.
        /// </remarks>
        [KRPCProperty]
        public float Up {
            get { return PilotAddon.Get (InternalVessel).Up; }
            set { PilotAddon.Set (InternalVessel).Up = value; }
        }

        /// <summary>
        /// The state of the right translational control.
        /// A value between -1 and 1.
        /// Equivalent to the j and l keys.
        /// </summary>
        /// <remarks>
        /// The getter returns the input currently applied to the vessel, which
        /// combines the input set by kRPC with any keyboard, SAS and trim input.
        /// It refreshes one physics tick after a set, so a read immediately after
        /// a set returns the previously applied value rather than the value just set.
        /// </remarks>
        [KRPCProperty]
        public float Right {
            get { return PilotAddon.Get (InternalVessel).Right; }
            set { PilotAddon.Set (InternalVessel).Right = value; }
        }

        /// <summary>
        /// The state of the wheel throttle.
        /// A value between -1 and 1.
        /// A value of 1 rotates the wheels forwards, a value of -1 rotates
        /// the wheels backwards.
        /// </summary>
        /// <remarks>
        /// The getter returns the input currently applied to the vessel, which
        /// combines the input set by kRPC with any keyboard, SAS and trim input.
        /// It refreshes one physics tick after a set, so a read immediately after
        /// a set returns the previously applied value rather than the value just set.
        /// </remarks>
        [KRPCProperty]
        public float WheelThrottle {
            get { return PilotAddon.Get (InternalVessel).WheelThrottle; }
            set { PilotAddon.Set (InternalVessel).WheelThrottle = value; }
        }

        /// <summary>
        /// The state of the wheel steering.
        /// A value between -1 and 1.
        /// A value of 1 steers to the left, and a value of -1 steers to the right.
        /// </summary>
        /// <remarks>
        /// The getter returns the input currently applied to the vessel, which
        /// combines the input set by kRPC with any keyboard, SAS and trim input.
        /// It refreshes one physics tick after a set, so a read immediately after
        /// a set returns the previously applied value rather than the value just set.
        /// </remarks>
        [KRPCProperty]
        public float WheelSteering {
            get { return PilotAddon.Get (InternalVessel).WheelSteer; }
            set { PilotAddon.Set (InternalVessel).WheelSteer = value; }
        }

        /// <summary>
        /// The state of CustomAxis01.
        /// A value between -1 and 1.
        /// </summary>
        [KRPCProperty]
        public float CustomAxis01 {
            get { return PilotAddon.Get (InternalVessel).CustomAxis01; }
            set { PilotAddon.Set (InternalVessel).CustomAxis01 = value; }
        }

        /// <summary>
        /// The state of CustomAxis02.
        /// A value between -1 and 1.
        /// </summary>
        [KRPCProperty]
        public float CustomAxis02 {
            get { return PilotAddon.Get (InternalVessel).CustomAxis02; }
            set { PilotAddon.Set (InternalVessel).CustomAxis02 = value; }
        }

        /// <summary>
        /// The state of CustomAxis03.
        /// A value between -1 and 1.
        /// </summary>
        [KRPCProperty]
        public float CustomAxis03 {
            get { return PilotAddon.Get (InternalVessel).CustomAxis03; }
            set { PilotAddon.Set (InternalVessel).CustomAxis03 = value; }
        }

        /// <summary>
        /// The state of CustomAxis04.
        /// A value between -1 and 1.
        /// </summary>
        [KRPCProperty]
        public float CustomAxis04 {
            get { return PilotAddon.Get (InternalVessel).CustomAxis04; }
            set { PilotAddon.Set (InternalVessel).CustomAxis04 = value; }
        }

        /// <summary>
        /// The current stage of the vessel. Corresponds to the stage number in
        /// the in-game UI.
        /// </summary>
        [KRPCProperty]
        public int CurrentStage {
            get { return InternalVessel.currentStage; }
        }

        /// <summary>
        /// Activates the next stage. Equivalent to pressing the space bar in-game.
        /// </summary>
        /// <returns>A list of vessel objects that are jettisoned from the active vessel.</returns>
        /// <remarks>
        /// When called, the active vessel may change. It is therefore possible that,
        /// after calling this function, the object(s) returned by previous call(s) to
        /// <see cref="SpaceCenter.ActiveVessel"/> no longer refer to the active vessel.
        /// Throws an exception if staging is locked.
        /// </remarks>
        [KRPCMethod]
        public IList<Vessel> ActivateNextStage ()
        {
            CheckActiveVessel ();
            if (StageLock)
                throw new InvalidOperationException("Staging is locked");
            if (!StageManager.CanSeparate)
                throw new YieldException<Func<IList<Vessel>>> (ActivateNextStage);
            var preVessels = FlightGlobals.Vessels.ToArray ();
            StageManager.ActivateNextStage ();
            return PostActivateStage (preVessels);
        }

        IList<Vessel> PostActivateStage (global::Vessel[] preVessels)
        {
            if (!StageManager.CanSeparate)
                throw new YieldException<Func<IList<Vessel>>> (() => PostActivateStage(preVessels));
            var postVessels = FlightGlobals.Vessels;
            return postVessels.Except (preVessels).Select (vessel => new Vessel (vessel)).ToList ();
        }

        /// <summary>
        /// Whether staging is locked on the vessel.
        /// </summary>
        /// <remarks>
        /// This is equivalent to locking the staging using Alt+L
        /// </remarks>
        [KRPCProperty]
        public bool StageLock
        {
            get { return InputLockManager.GetControlLock("manualStageLock") == ControlTypes.STAGING; }
            set {
                if (value)
                    InputLockManager.SetControlLock(ControlTypes.STAGING, "manualStageLock");
                else
                    InputLockManager.RemoveControlLock("manualStageLock");
                // Alt+L toggles this flag alongside the input lock, and decides from it
                // whether the next press locks or unlocks. Setting it keeps the keybinding
                // in step, so the next press does the opposite of what was set here
                if (FlightInputHandler.fetch != null)
                    FlightInputHandler.fetch.stageLock = value;
            }
        }

        /// <summary>
        /// Returns <c>true</c> if the given action group is enabled.
        /// </summary>
        /// <param name="group">
        /// A number between 0 and 9 inclusive,
        /// or between 0 and 250 inclusive when Extended Action Groups is installed.
        /// </param>
        [KRPCMethod]
        public bool GetActionGroup (uint group)
        {
            var vessel = InternalVessel;
            if (AGExt.Installed) {
                if (group > 250)
                    throw new ArgumentException ("Action group must be between 0 and 250 inclusive");
                return AGExt.AGX2VslGroupState (vessel.rootPart.flightID, (int)group);
            } else {
                if (group > 9)
                    throw new ArgumentException ("Action group must be between 0 and 9 inclusive");
                return vessel.ActionGroups.groups [BaseAction.GetGroupIndex (ActionGroupExtensions.GetActionGroup (group))];
            }
        }

        /// <summary>
        /// Sets the state of the given action group.
        /// </summary>
        /// <param name="group">
        /// A number between 0 and 9 inclusive,
        /// or between 0 and 250 inclusive when Extended Action Groups is installed.
        /// </param>
        /// <param name="state"></param>
        [KRPCMethod]
        public void SetActionGroup (uint group, bool state)
        {
            var vessel = InternalVessel;
            if (AGExt.Installed) {
                if (group > 250)
                    throw new ArgumentException ("Action group must be between 0 and 250 inclusive");
                AGExt.AGX2VslActivateGroup (vessel.rootPart.flightID, (int)group, state);
            } else {
                if (group > 9)
                    throw new ArgumentException ("Action group must be between 0 and 9 inclusive");
                vessel.ActionGroups.SetGroup (ActionGroupExtensions.GetActionGroup (group), state);
            }
        }

        /// <summary>
        /// Toggles the state of the given action group.
        /// </summary>
        /// <param name="group">
        /// A number between 0 and 9 inclusive,
        /// or between 0 and 250 inclusive when Extended Action Groups is installed.
        /// </param>
        [KRPCMethod]
        public void ToggleActionGroup (uint group)
        {
            var vessel = InternalVessel;
            if (AGExt.Installed) {
                if (group > 250)
                    throw new ArgumentException ("Action group must be between 0 and 250 inclusive");
                AGExt.AGX2VslToggleGroup (vessel.rootPart.flightID, (int)group);
            } else {
                if (group > 9)
                    throw new ArgumentException ("Action group must be between 0 and 9 inclusive");
                vessel.ActionGroups.ToggleGroup (ActionGroupExtensions.GetActionGroup (group));
            }
        }

        /// <summary>
        /// Returns a list of all the part actions that are assigned to the given action group.
        /// Each entry identifies the part, the part module, and the action's name and identifier.
        /// Returns an empty list if no actions are assigned to the group.
        /// </summary>
        /// <param name="group">
        /// A number between 0 and 9 inclusive,
        /// or between 0 and 250 inclusive when Extended Action Groups is installed.
        /// </param>
        /// <remarks>
        /// For stock action groups, the assignments are read from each part action directly.
        /// When Extended Action Groups is installed, the assignments are queried from
        /// the mod instead, so that actions assigned to its additional groups are included.
        /// </remarks>
        [KRPCMethod]
        public IList<Parts.ActionGroupAction> GetActionGroupActions (uint group)
        {
            var vessel = InternalVessel;
            var result = new List<Parts.ActionGroupAction> ();
            if (AGExt.Installed) {
                if (group > 250)
                    throw new ArgumentException ("Action group must be between 0 and 250 inclusive");
                var parts = new Dictionary<global::Part, Parts.Part> ();
                foreach (var entry in AGExt.GroupActions (vessel.rootPart.flightID, (int)group)) {
                    Parts.Part part;
                    if (!parts.TryGetValue (entry.Item1, out part)) {
                        part = new Parts.Part (entry.Item1);
                        parts [entry.Item1] = part;
                    }
                    var module = FindModule (part, entry.Item1, entry.Item2);
                    result.Add (new Parts.ActionGroupAction (part, module, entry.Item2.guiName, entry.Item2.name));
                }
            } else {
                if (group > 9)
                    throw new ArgumentException ("Action group must be between 0 and 9 inclusive");
                var target = ActionGroupExtensions.GetActionGroup (group);
                foreach (var kspPart in vessel.parts) {
                    Parts.Part part = null;
                    foreach (PartModule partModule in kspPart.Modules) {
                        Parts.Module module = null;
                        foreach (BaseAction action in partModule.Actions) {
                            if ((action.actionGroup & target) == target) {
                                if (part == null)
                                    part = new Parts.Part (kspPart);
                                if (module == null)
                                    module = Parts.Module.Create (part, partModule);
                                result.Add (new Parts.ActionGroupAction (part, module, action.guiName, action.name));
                            }
                        }
                    }
                }
            }
            return result;
        }

        static Parts.Module FindModule (Parts.Part part, global::Part kspPart, BaseAction action)
        {
            foreach (PartModule partModule in kspPart.Modules)
                if (partModule.Actions.Any (a => ReferenceEquals (a, action)))
                    return Parts.Module.Create (part, partModule);
            return null;
        }

        /// <summary>
        /// Creates a maneuver node at the given universal time, and returns a
        /// <see cref="Node"/> object that can be used to modify it.
        /// Optionally sets the magnitude of the delta-v for the maneuver node
        /// in the prograde, normal and radial directions.
        /// </summary>
        /// <param name="ut">Universal time of the maneuver node.</param>
        /// <param name="prograde">Delta-v in the prograde direction.</param>
        /// <param name="normal">Delta-v in the normal direction.</param>
        /// <param name="radial">Delta-v in the radial direction.</param>
        [KRPCMethod]
        public Node AddNode (double ut, float prograde = 0, float normal = 0, float radial = 0)
        {
            CheckManeuverNodes ();
            return new Node (InternalVessel, ut, prograde, normal, radial);
        }

        /// <summary>
        /// Returns a list of all existing maneuver nodes, ordered by time from first to last.
        /// </summary>
        [KRPCProperty]
        public IList<Node> Nodes {
            get {
                CheckManeuverNodes ();
                return FlightGlobals.ActiveVessel.patchedConicSolver.maneuverNodes.Select (x => new Node (FlightGlobals.ActiveVessel, x)).OrderBy (x => x.UT).ToList ();
            }
        }

        /// <summary>
        /// Remove all maneuver nodes.
        /// </summary>
        [KRPCMethod]
        public void RemoveNodes ()
        {
            CheckManeuverNodes ();
            foreach (var node in InternalVessel.patchedConicSolver.maneuverNodes.ToArray ())
                node.RemoveSelf ();
            // TODO: delete the Node objects
        }

        /// <summary>
        /// The ladder the kerbal is holding on to, or <c>null</c> if it is not holding one
        /// or the vessel is not a kerbal on EVA.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Parts.Part Ladder {
            get {
                var eva = InternalVessel.evaController;
                if (eva == null || !eva.OnALadder)
                    return null;
                var part = eva.LadderPart;
                return part == null ? null : new Parts.Part (part);
            }
        }

        /// <summary>
        /// The part whose hatch the kerbal is standing at, and so the one
        /// <see cref="Board"/> would put it in. <c>null</c> if it is not at a hatch or the
        /// vessel is not a kerbal on EVA.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Parts.Part Airlock {
            get {
                var eva = InternalVessel.evaController;
                if (eva == null)
                    return null;
                var part = eva.CurrentAirlock ();
                return part == null ? null : new Parts.Part (part);
            }
        }

        /// <summary>
        /// Take hold of the ladder the kerbal is standing at, as pressing the grab key
        /// in-game does. A kerbal can only take hold of a ladder it is already alongside;
        /// it does not walk to one. <see cref="Ladder"/> reports the one it ends up
        /// holding. Does nothing if the kerbal is already holding a ladder.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the vessel is not a kerbal on EVA, if there is no ladder
        /// within reach, or if the kerbal is doing something it cannot grab a ladder from.
        /// </remarks>
        [KRPCMethod]
        public void GrabLadder ()
        {
            var eva = CheckEVA ();
            if (eva.OnALadder)
                return;
            if (!eva.LadderInReach ())
                throw new InvalidOperationException ("The kerbal is not alongside a ladder");
            if (!eva.fsm.Started || !eva.fsm.CurrentState.IsValid (eva.On_ladderGrabStart))
                throw new InvalidOperationException (
                    "The kerbal must be standing still to take hold of a ladder");
            eva.fsm.RunEvent (eva.On_ladderGrabStart);
        }

        /// <summary>
        /// Let go of the ladder the kerbal is holding, as pressing the jump key in-game
        /// does. Does nothing if it is not holding one.
        /// </summary>
        /// <remarks>
        /// Throws an exception if the vessel is not a kerbal on EVA.
        /// </remarks>
        [KRPCMethod]
        public void ReleaseLadder ()
        {
            var eva = CheckEVA ();
            if (!eva.OnALadder)
                return;
            ReleaseLadderWhenAble (eva, 0);
        }

        static void ReleaseLadderWhenAble (KerbalEVA eva, int tick)
        {
            if (eva == null || eva.vessel == null || !eva.OnALadder)
                return;
            // A kerbal that has just taken hold of a ladder is still swinging onto it, and
            // cannot let go again until it is on, so wait for it
            if (!eva.fsm.Started || !eva.fsm.CurrentState.IsValid (eva.On_ladderLetGo)) {
                if (tick > 200)
                    throw new InvalidOperationException (
                        "The kerbal cannot let go of the ladder from what it is currently doing");
                throw new YieldException<Action> (() => ReleaseLadderWhenAble (eva, tick + 1));
            }
            eva.fsm.RunEvent (eva.On_ladderLetGo);
        }

        /// <summary>
        /// Climb into the part whose hatch the kerbal is standing at, ending the EVA. The
        /// kerbal takes a seat in that part and its own vessel ceases to exist. If the
        /// kerbal was the active vessel, the game switches to the vessel it boarded.
        /// </summary>
        /// <remarks>
        /// A kerbal can only board through a hatch it is already at, which
        /// <see cref="Airlock"/> reports; it does not walk to one. Throws an exception if
        /// the vessel is not a kerbal on EVA, if the kerbal is not at a hatch, if boarding
        /// is disabled for the game, if the part has no free seat, or if the kerbal is
        /// carrying science data that the part cannot store, as the game asks what to do
        /// with it in that case.
        /// </remarks>
        [KRPCMethod]
        public void Board ()
        {
            var eva = CheckEVA ();
            if (!HighLogic.CurrentGame.Parameters.Flight.CanBoard)
                throw new InvalidOperationException ("Boarding is disabled for this game");
            var part = eva.CurrentAirlock ();
            if (part == null)
                throw new InvalidOperationException ("The kerbal is not at a hatch it can board through");
            if (part.protoModuleCrew.Count >= part.CrewCapacity)
                throw new InvalidOperationException ("The part has no free seat for the kerbal");
            if (CarryingScienceData (eva.vessel) &&
                part.FindModuleImplementing<ModuleScienceContainer> () == null)
                throw new InvalidOperationException (
                    "The kerbal is carrying science data and the part cannot store it. " +
                    "Transfer or discard the data before boarding.");
            var crewMember = eva.vessel.GetVesselCrew () [0];
            eva.BoardPart (part);
            throw new YieldException<Action> (() => WaitForBoard (crewMember, part, 0));
        }

        static bool CarryingScienceData (global::Vessel vessel)
        {
            foreach (var part in vessel.parts)
                foreach (PartModule module in part.Modules) {
                    var container = module as IScienceDataContainer;
                    if (container != null && container.GetScienceCount () > 0)
                        return true;
                }
            return false;
        }

        static void WaitForBoard (ProtoCrewMember crewMember, global::Part part, int tick)
        {
            // The kerbal is aboard once it appears in the part's crew; a vessel switch
            // cannot signal it, as the game only switches when the kerbal was the active
            // vessel. Waiting for the part's vessel to also be unpacked hands control
            // back only once that vessel can be flown.
            if (part != null && part.protoModuleCrew.Contains (crewMember) && !part.vessel.packed)
                return;
            if (tick > 200)
                throw new InvalidOperationException ("The kerbal failed to board the vessel");
            throw new YieldException<Action> (() => WaitForBoard (crewMember, part, tick + 1));
        }

        KerbalEVA CheckEVA ()
        {
            var eva = InternalVessel.evaController;
            if (eva == null)
                throw new InvalidOperationException ("The vessel is not a kerbal on EVA");
            return eva;
        }

        void CheckActiveVessel ()
        {
            if (vesselId != FlightGlobals.ActiveVessel.id)
                throw new InvalidOperationException ("Not the active vessel");
        }

        void CheckManeuverNodes ()
        {
            CheckActiveVessel ();
            if (FlightGlobals.ActiveVessel.patchedConicSolver == null)
                throw new InvalidOperationException ("Maneuver node editing is not available. Either the vessel is in a situation where maneuver nodes cannot be used, or the tracking station has not been upgraded to support them.");
        }
    }
}
