using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KRPC.Service;
using KRPC.Service.Attributes;
using KRPC.SpaceCenter.ExtensionMethods;
using KRPC.Utils;

namespace KRPC.SpaceCenter.Services.Parts
{
    /// <summary>
    /// Obtained by calling <see cref="Part.Experiment"/>.
    /// </summary>
    /// <remarks>
    /// Includes the experiments of DMagic's DMModuleScienceAnimateGeneric.
    /// </remarks>
    [KRPCClass (Service = "SpaceCenter")]
    public class Experiment : Equatable<Experiment>, IGameObjectState
    {
        ModuleRef experimentRef;

        internal Experiment(Part part, ModuleScienceExperiment experiment_)
        {
            if (experiment_ == null)
                throw new ArgumentException ("Part is not a science experiment");
            Part = part;
            experimentRef = ModuleRef.ForModule (experiment_);
        }

        ModuleScienceExperiment InternalExperiment {
            get { return (ModuleScienceExperiment)experimentRef.Get (Part.InternalPart); }
        }

        // Note: IScienceDataContainer needs to be used for some methods, rather than
        // ModuleScienceExperiment, as method dispatch uses the wrong method implementation for
        // DMagic science experiments
        IScienceDataContainer InternalDataContainer {
            get { return InternalExperiment; }
        }

        /// <summary>
        /// The state of the part carrying the experiment, or destroyed once that part loses
        /// the module.
        /// </summary>
        public GameObjectState GameObjectState {
            get { return experimentRef.StateOn (Part); }
        }

        /// <summary>
        /// Returns true if the objects are equal.
        /// </summary>
        public override bool Equals (Experiment other)
        {
            return !ReferenceEquals (other, null) && Part == other.Part && experimentRef == other.experimentRef;
        }

        /// <summary>
        /// Hash code for the object.
        /// </summary>
        public override int GetHashCode ()
        {
            return Hash.Of (Part).And (experimentRef);
        }

        /// <summary>
        /// The part object for this experiment.
        /// </summary>
        [KRPCProperty]
        public Part Part { get; private set; }


        /// <summary>
        /// Internal name of the experiment, as used in
        /// <a href="https://wiki.kerbalspaceprogram.com/wiki/CFG_File_Documentation">part cfg files</a>.
        /// </summary>
        [KRPCProperty]
        public string Name
        {
            get { return InternalExperiment.experimentID; }
        }

        /// <summary>
        /// Title of the experiment, as shown on the in-game UI.
        /// Throws an exception if the game has no definition of the experiment, as for the
        /// scanning arms of Breaking Ground.
        /// </summary>
        [KRPCProperty]
        public string Title
        {
            get {
                // Note: the module leaves its experiment unset when its deploy event is disabled.
                var experiment = ResearchAndDevelopment.GetExperiment (Name);
                if (experiment == null)
                    throw new InvalidOperationException ("Experiment " + Name + " has no definition");
                return experiment.experimentTitle;
            }
        }

        /// <summary>
        /// Run the experiment.
        /// </summary>
        [KRPCMethod (GameScene = GameScene.Flight)]
        public void Run ()
        {
            if (HasData)
                throw new InvalidOperationException ("Experiment already contains data");
            if (Inoperable)
                throw new InvalidOperationException ("Experiment is inoperable");
            var run = runners.GetOrAdd (InternalExperiment.GetType (), Runner);
            if (run == null)
                throw new InvalidOperationException ("Failed to find a gather data method for this experiment");
            run (InternalExperiment);
        }

        // Keyed by module type, as other mods subclass the stock module
        static readonly Dictionary<Type, Action<ModuleScienceExperiment>> runners =
            new Dictionary<Type, Action<ModuleScienceExperiment>> ();

        static Action<ModuleScienceExperiment> Runner (Type type)
        {
            // Stock experiments. KSP has no public method that runs an experiment without
            // also showing the results dialog: DeployExperiment, DeployAction and
            // DeployExperimentExternal all start gatherData(showDialog: true), and the only
            // dialog-free caller, OnActive, is gated on staging configuration. So invoke the
            // private gatherData coroutine directly, mirroring KSP's own staging path.
            var gatherData = Accessor.Method<Func<ModuleScienceExperiment, bool, IEnumerator>> (type, "gatherData");
            if (gatherData != null)
                return experiment => experiment.StartCoroutine (gatherData (experiment, false));
            // DMagic experiments
            var gatherScienceData = Accessor.Method<Action<ModuleScienceExperiment, bool>> (type, "gatherScienceData");
            if (gatherScienceData != null)
                return experiment => gatherScienceData (experiment, true);
            return null;
        }

        /// <summary>
        /// Transmit all experimental data contained by this part.
        /// </summary>
        [KRPCMethod (GameScene = GameScene.Flight)]
        public void Transmit ()
        {
            var data = InternalDataContainer.GetData ();
            for (int i = 0; i < data.Length; i++) {
                // Use ExperimentResultDialogPage to compute the science value
                // This object creation modifies the data object
                new ExperimentResultDialogPage(
                    InternalExperiment.part, data[i], data[i].baseTransmitValue, data[i].transmitBonus,
                    false, string.Empty, false,
                    new ScienceLabSearch(InternalExperiment.part.vessel, data[i]),
                    null, null, null, null);
            }
            var transmitter = ScienceUtil.GetBestTransmitter(InternalExperiment.vessel);
            if (transmitter == null)
                throw new InvalidOperationException ("No transmitters available to transmit the data");
            transmitter.TransmitData (data.ToList ());
            for (int i = 0; i < data.Length; i++)
                InternalDataContainer.DumpData(data[i]);
            if (InternalExperiment.useCooldown)
                InternalExperiment.cooldownToGo = InternalExperiment.cooldownTimer;
        }

        /// <summary>
        /// Dump the experimental data contained by the experiment.
        /// </summary>
        [KRPCMethod (GameScene = GameScene.Flight)]
        public void Dump ()
        {
            foreach (var data in InternalDataContainer.GetData ())
                InternalDataContainer.DumpData (data);
        }

        /// <summary>
        /// Reset the experiment.
        /// </summary>
        [KRPCMethod (GameScene = GameScene.Flight)]
        public void Reset ()
        {
            if (Inoperable)
                throw new InvalidOperationException ("Experiment is inoperable");
            InternalExperiment.ResetExperiment ();
            // ResetExperiment only clears the base ModuleScienceExperiment slot. DMagic science
            // experiments keep their results in their own IScienceDataContainer, which the base
            // reset leaves untouched, so dump the container through the interface reference too.
            foreach (var data in InternalDataContainer.GetData ())
                InternalDataContainer.DumpData (data);
        }

        /// <summary>
        /// Whether the experiment is inoperable.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool Inoperable {
            get { return InternalExperiment.Inoperable; }
        }

        /// <summary>
        /// Whether the experiment has been deployed.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool Deployed {
            get { return InternalExperiment.Deployed; }
        }

        /// <summary>
        /// Whether the experiment can be re-run.
        /// </summary>
        [KRPCProperty]
        public bool Rerunnable {
            get { return InternalDataContainer.IsRerunnable (); }
        }

        /// <summary>
        /// Whether the experiment contains data.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool HasData {
            get { return InternalDataContainer.GetData().Any (); }
        }

        /// <summary>
        /// The data contained in this experiment.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public IList<ScienceData> Data {
            get { return InternalDataContainer.GetData().Select (data => new ScienceData (Part.InternalPart, data)).ToList (); }
        }

        /// <summary>
        /// Determines if the experiment is available given the current conditions.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public bool Available {
            get {
                var vessel = Part.InternalPart.vessel;
                var situation = ScienceUtil.GetExperimentSituation (vessel);
                var rndExperiment = ResearchAndDevelopment.GetExperiment (InternalExperiment.experimentID);
                return rndExperiment.IsAvailableWhile (situation, vessel.mainBody);
            }
        }

        /// <summary>
        /// The name of the biome the experiment is currently in.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public string Biome {
            get {
                var vessel = Part.InternalPart.vessel;
                var biome = vessel.LandedInKSC ? getKSCBiome (vessel)
                    : ScienceUtil.GetExperimentBiome (vessel.mainBody, vessel.latitude, vessel.longitude);
                return biome.Replace (" ", string.Empty);
            }
        }

        static string getKSCBiome (global::Vessel vessel)
        {
            var at = vessel.landedAt;
            return at == "KSC" ? at : at.Replace ("KSC", string.Empty).Replace ("Grounds", string.Empty).Replace ("_", string.Empty);
        }

        /// <summary>
        /// Containing information on the corresponding specific science result for the current
        /// conditions. Returns <c>null</c> if the experiment is unavailable.
        /// </summary>
        [KRPCProperty (GameScene = GameScene.Flight)]
        public ScienceSubject? ScienceSubject {
            get {
                if (!Available)
                    return null;
                var id = InternalExperiment.experimentID;
                var vessel = Part.InternalPart.vessel;
                var bodyName = vessel.mainBody.name;
                var situation = ScienceUtil.GetExperimentSituation (vessel);
                var rndExperiment = ResearchAndDevelopment.GetExperiment (id);
                var biome = rndExperiment.BiomeIsRelevantWhile (situation) ? Biome : string.Empty;
                var subjectId = string.Format (CultureInfo.InvariantCulture, "{0}@{1}{2}{3}", id, bodyName, situation, biome);
                var subject = ResearchAndDevelopment.GetSubjectByID (subjectId);
                subject = subject ?? new global::ScienceSubject (rndExperiment, situation, vessel.mainBody, biome);
                return new ScienceSubject (subject);
            }
        }
    }
}
