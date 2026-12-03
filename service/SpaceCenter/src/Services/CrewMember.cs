using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using ObjectDestroyedException = KRPC.Service.KRPC.ObjectDestroyedException;
using ObjectNotLoadedException = KRPC.Service.KRPC.ObjectNotLoadedException;

namespace KRPC.SpaceCenter.Services
{
    /// <summary>
    /// A Kerbal in the crew roster. Can be obtained using <see cref="Vessel.Crew"/>,
    /// <see cref="SpaceCenter.Kerbals"/> or <see cref="SpaceCenter.GetKerbal"/>.
    /// </summary>
    [KRPCClass (Service = "SpaceCenter")]
    public class CrewMember : Equatable<CrewMember>, IGameObjectState
    {
        /// <summary>
        /// Construct a crew member from a KSP crew member.
        /// </summary>
        public CrewMember (ProtoCrewMember crewMember)
        {
            m_protoCrewMemberName = crewMember.name;
        }

        /// <summary>
        /// The state of the crew member, who is live while the game holds them on its
        /// roster. A game that has yet to be loaded has no roster, and leaves the crew
        /// member dormant.
        /// </summary>
        public GameObjectState GameObjectState {
            get {
                var roster = HighLogic.CurrentGame?.CrewRoster;
                if (roster == null)
                    return GameObjectState.Dormant;
                return roster [m_protoCrewMemberName] != null
                    ? GameObjectState.Live : GameObjectState.Destroyed;
            }
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        /// <remarks>
        /// The kerbal's name is what this stands for, and comparing it is all this may do.
        /// The object store compares and hashes the objects it holds, including while removing
        /// one whose kerbal the game no longer has, so this has to agree with the hash code
        /// wherever the hash code can be taken. Looking the kerbal up here instead would make
        /// two objects standing for different kerbals the game no longer has, which both look
        /// up to nothing, compare equal while hashing differently.
        /// </remarks>
        public override bool Equals (CrewMember other)
        {
            return !ReferenceEquals (other, null) &&
            m_protoCrewMemberName == other.m_protoCrewMemberName;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return m_protoCrewMemberName.GetHashCode ();
        }

        /// <summary>
        /// The KSP crew member.
        /// </summary>
        public ProtoCrewMember InternalCrewMember
        {
            get
            {
                var crewMember = HighLogic.CurrentGame?.CrewRoster?[m_protoCrewMemberName];
                if (crewMember == null)
                    throw NotResolvable ();
                return crewMember;
            }
        }

        /// <summary>
        /// The error to raise when the roster has no kerbal with the name, which
        /// <see cref="GameObjectState" /> decides between.
        /// </summary>
        Exception NotResolvable ()
        {
            if (GameObjectState == GameObjectState.Destroyed)
                return new ObjectDestroyedException (
                    "The crew member no longer exists, as the game has no kerbal with their name.");
            return new ObjectNotLoadedException (
                "The crew member is not loaded, as no game is loaded. " +
                "They can be used again once a game is.");
        }
        readonly string m_protoCrewMemberName;

        /// <summary>
        /// The crew members name.
        /// </summary>
        [KRPCProperty]
        public string Name {
            get { return InternalCrewMember.name; }
            set { InternalCrewMember.ChangeName (value); }
        }

        /// <summary>
        /// The type of crew member.
        /// </summary>
        [KRPCProperty]
        public CrewMemberType Type {
            get { return InternalCrewMember.type.ToCrewMemberType(); }
        }

        /// <summary>
        /// Whether the crew member is on a mission, assigned to a vessel.
        /// </summary>
        [KRPCProperty]
        public bool OnMission {
            get { return InternalCrewMember.rosterStatus == ProtoCrewMember.RosterStatus.Assigned; }
        }

        /// <summary>
        /// Whether the crew member is inactive, and so unavailable for a mission until
        /// <see cref="InactiveUntil"/>.
        /// </summary>
        [KRPCProperty]
        public bool Inactive {
            get { return InternalCrewMember.inactive; }
        }

        /// <summary>
        /// The universal time at which the crew member stops being inactive, in seconds.
        /// Returns <c>null</c> if the crew member is not inactive.
        /// </summary>
        [KRPCProperty]
        public double? InactiveUntil {
            get {
                var crewMember = InternalCrewMember;
                return crewMember.inactive ? crewMember.inactiveTimeEnd : (double?)null;
            }
        }

        /// <summary>
        /// The crew members courage.
        /// </summary>
        [KRPCProperty]
        public float Courage {
            get { return InternalCrewMember.courage; }
            set { InternalCrewMember.courage = value; }
        }

        /// <summary>
        /// The crew members stupidity.
        /// </summary>
        [KRPCProperty]
        public float Stupidity {
            get { return InternalCrewMember.stupidity; }
            set { InternalCrewMember.stupidity = value; }
        }

        /// <summary>
        /// The crew members experience.
        /// </summary>
        [KRPCProperty]
        public float Experience {
            get { return InternalCrewMember.experience; }
            set {
                var crewMember = InternalCrewMember;
                var level = KerbalRoster.CalculateExperienceLevel (value);
                crewMember.experience = value;
                // The navball SAS buttons and the crew portraits update on this event
                if (crewMember.experienceLevel != level) {
                    crewMember.experienceLevel = level;
                    GameEvents.onKerbalLevelUp.Fire (crewMember);
                }
            }
        }

        /// <summary>
        /// The crew member's experience level, the number of stars, from 0 to 5.
        /// </summary>
        [KRPCProperty]
        public int ExperienceLevel {
            get { return InternalCrewMember.experienceLevel; }
        }

        /// <summary>
        /// Whether the crew member is a badass.
        /// </summary>
        [KRPCProperty]
        public bool Badass {
            get { return InternalCrewMember.isBadass; }
            set { InternalCrewMember.isBadass = value; }
        }

        /// <summary>
        /// Whether the crew member is a veteran.
        /// </summary>
        [KRPCProperty]
        public bool Veteran {
            get { return InternalCrewMember.veteran; }
            set { InternalCrewMember.veteran = value; }
        }

        /// <summary>
        /// The crew member's job.
        /// </summary>
        [KRPCProperty]
        public string Trait => InternalCrewMember.trait;

        /// <summary>
        /// The crew member's gender.
        /// </summary>
        [KRPCProperty]
        public CrewMemberGender Gender {
            get { return (CrewMemberGender)InternalCrewMember.gender; }
        }

        /// <summary>
        /// The crew member's current roster status.
        /// </summary>
        [KRPCProperty]
        public RosterStatus RosterStatus {
            get { return (RosterStatus)InternalCrewMember.rosterStatus; }
        }

        /// <summary>
        /// The part containing the crew member. Returns <c>null</c> if the crew member is not
        /// occupying a part, or the vessel containing the part is not loaded.
        /// </summary>
        [KRPCProperty (Nullable = true, GameScene = GameScene.Flight)]
        public Parts.Part Part {
            get {
                var part = InternalPart;
                return part == null ? null : new Parts.Part (part);
            }
        }

        /// <summary>
        /// The KSP part the crew member is occupying, or <c>null</c> if it is not in one or
        /// the vessel containing it is not loaded.
        /// </summary>
        global::Part InternalPart {
            get {
                var crewMember = InternalCrewMember;
                if (crewMember == null)
                    return null;
                var seat = crewMember.seat;
                var part = seat == null ? null : seat.part;
                if (part == null || !part.protoModuleCrew.Contains (crewMember)) {
                    // The seat is null when the part's IVA model is not instantiated, but the
                    // part's crew manifest remains available.
                    part = FlightGlobals.VesselsLoaded
                        .SelectMany (vessel => vessel.parts)
                        .FirstOrDefault (candidate => candidate.protoModuleCrew.Contains (crewMember));
                }
                return part;
            }
        }

        /// <summary>
        /// Send the crew member outside on EVA, through the hatch of the part it is in, and
        /// return the vessel it becomes. The game switches to that vessel, which can then be
        /// walked around and flown using its <see cref="Vessel.Control"/>, and brought back
        /// in with <see cref="Control.Board"/>. The kerbal climbs out onto the ladder by the
        /// hatch, if there is one.
        /// </summary>
        /// <remarks>
        /// Throws an exception if EVA is disabled for the game, if the crew member is not in
        /// a loaded vessel, if it is already on EVA, or if every hatch out of the part it is
        /// in is obstructed.
        /// </remarks>
        [KRPCMethod (GameScene = GameScene.Flight)]
        public Vessel EVA ()
        {
            if (!HighLogic.CurrentGame.Parameters.Flight.CanEVA)
                throw new InvalidOperationException ("EVA is disabled for this game");
            var crewMember = InternalCrewMember;
            var part = InternalPart;
            if (part == null)
                throw new InvalidOperationException ("The crew member is not in a loaded vessel");
            if (part.vessel.isEVA)
                throw new InvalidOperationException ("The crew member is already on EVA");
            // A kerbal spawned during the physics step, where RPCs run, can leave the hatch
            // at tens of meters per second and be thrown off the ladder. We spawn it from
            // Update, as the game's EVA button does
            var spawn = new EVASpawn ();
            DeferredActions.Enqueue (() => {
                try {
                    if (part != null && part.vessel != null && part.vessel.loaded)
                        spawn.Kerbal = FlightEVA.fetch.spawnEVA (crewMember, part, part.airlock, true);
                } catch (Exception exn) {
                    // Passed to the RPC waiting for the spawn
                    spawn.Error = exn;
                } finally {
                    spawn.Done = true;
                }
            });
            return WaitForSpawn (spawn, crewMember.name, part.partInfo.title, 0);
        }

        sealed class EVASpawn
        {
            public bool Done;
            public KerbalEVA Kerbal;
            public Exception Error;
        }

        static Vessel WaitForSpawn (EVASpawn spawn, string name, string title, int tick)
        {
            if (!spawn.Done) {
                if (tick > 500)
                    throw new InvalidOperationException ("The kerbal failed to leave the vessel");
                throw new YieldException<Func<Vessel>> (() => WaitForSpawn (spawn, name, title, tick + 1));
            }
            if (spawn.Error != null)
                throw new InvalidOperationException ("Failed to send " + name + " on EVA: " + spawn.Error.Message, spawn.Error);
            if (spawn.Kerbal == null)
                throw new InvalidOperationException (
                    "Failed to send " + name + " on EVA; every hatch out of " + title +
                    " may be obstructed");
            return WaitForEVA (spawn.Kerbal, 0);
        }

        static Vessel WaitForEVA (KerbalEVA eva, int tick)
        {
            // The game brings the kerbal into being over the following frames and then
            // switches to it, so wait for the vessel to be flyable and its state machine
            // to have started
            if (eva == null || eva.vessel == null)
                throw new InvalidOperationException ("The kerbal was destroyed while leaving the vessel");
            if (FlightGlobals.ActiveVessel == eva.vessel && eva.vessel.loaded && !eva.vessel.packed &&
                eva.fsm.Started)
                return WaitForLadder (eva, 0);
            if (tick > 500)
                throw new InvalidOperationException ("The kerbal failed to leave the vessel");
            throw new YieldException<Func<Vessel>> (() => WaitForEVA (eva, tick + 1));
        }

        static Vessel WaitForLadder (KerbalEVA eva, int tick)
        {
            // The game starts the kerbal on the ladder by the hatch only if the ladder's
            // trigger has registered it by then, which can take a few ticks longer. When
            // it has not, we take hold of the ladder once it has, or give up after 25
            // ticks for a hatch with no ladder
            if (eva == null || eva.vessel == null)
                throw new InvalidOperationException ("The kerbal was destroyed while leaving the vessel");
            if (!eva.autoGrabLadderOnStart || eva.OnALadder || tick > 25)
                return new Vessel (eva.vessel);
            if (eva.LadderInReach () && eva.fsm.CurrentState.IsValid (eva.On_ladderGrabStart)) {
                eva.fsm.RunEvent (eva.On_ladderGrabStart);
                return new Vessel (eva.vessel);
            }
            throw new YieldException<Func<Vessel>> (() => WaitForLadder (eva, tick + 1));
        }

        /// <summary>
        /// The crew member's suit type.
        /// </summary>
        [KRPCProperty]
        public SuitType SuitType {
            get { return (SuitType)InternalCrewMember.suit; }
            set { InternalCrewMember.suit = (ProtoCrewMember.KerbalSuit)value; }
        }

        /// <summary>
        /// The entries in the crew member's career flight log.
        /// </summary>
        [KRPCProperty]
        public IList<FlightLogEntry> CareerLog {
            get { return InternalCrewMember.careerLog.Entries.Select (entry => new FlightLogEntry (entry)).ToList (); }
        }
    }
}
