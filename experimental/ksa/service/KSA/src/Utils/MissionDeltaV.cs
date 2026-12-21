using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using KSA;

namespace KRPC.KSA.Utils
{
    /// <summary>
    /// The delta-V of a mission plan, computed as the game's mission planner window does. The
    /// window builds the stages it passes to the game's solver in private code, which this
    /// class copies.
    /// </summary>
    sealed class MissionDeltaV
    {
        MissionDeltaV (VehicleMissionStage[] stages, VehicleMissionDeltaVResult result)
        {
            Stages = stages;
            Result = result;
        }

        // The stages in the vehicle's sequence order, with their delta-V in vacuum
        public VehicleMissionStage[] Stages { get; }

        public VehicleMissionDeltaVResult Result { get; }

        public static double MarginScale {
            get { return VehicleMissionStock.GetMarginScale (GameSettings.Current.Simulation.VehicleMissionDeltaVMargin); }
        }

        public static MissionDeltaV Compute (Vehicle vehicle, VehicleMissionPlan plan, IParentBody home)
        {
            var tree = vehicle.Parts;
            plan.EnsureSteps (home);
            // The pressures the steps fly in, for the stages' thrust and exhaust speed in air
            var pressures = new List<float> ();
            VehicleMissionDeltaV.CollectPressures (plan, VehicleMissionSteps.FindInSystem, pressures);
            // Our own performance list, as the game's computes on the physics thread
            var performance = new SequencePerformanceList (tree);
            performance.RequestPlannerPressures (CollectionsMarshal.AsSpan (pressures), true);
            performance.RecomputePlannerIfPending (0);
            var planner = performance.Planner;
            var stages = FillStages (tree, planner, out var ratings);
            var start = plan.Start;
            var latitude = start != null && start.Situation == VehicleMissionStartSituation.Landed ? start.Latitude : Radians.Zero;
            var inputs = new VehicleMissionDeltaVInputs (MarginScale, latitude, FindFrontalArea (tree), plan.CruiseSpeedC);
            var flight = new VehicleMissionStepFlight [plan.Steps.Count];
            VehicleMissionFlight.FillStepFlight (vehicle, plan, flight);
            var result = new VehicleMissionDeltaVResult ();
            VehicleMissionDeltaV.Compute (
                plan, home, VehicleMissionSteps.FindInSystem,
                new VehicleMissionStageSet (stages, planner.Pressures, ratings), in inputs, result, flight);
            return new MissionDeltaV (stages, result);
        }

        // Each stage, and its share of the vacuum thrust and exhaust speed at each pressure
        static VehicleMissionStage[] FillStages (PartTree tree, SequencePlannerResult planner, out VehicleMissionStageRating[] ratings)
        {
            var performances = planner.Sequences;
            var sequences = tree.SequenceList.Sequences;
            var pressures = planner.Pressures;
            var count = Math.Min (performances.Length, sequences.Length);
            var stages = new VehicleMissionStage [count];
            ratings = new VehicleMissionStageRating [count * pressures.Length];
            // Each stage has its vacuum rating then one per pressure
            var stride = pressures.Length + 1;
            var rated = planner.Ratings;
            for (int i = 0; i < count; i++) {
                ref var performance = ref performances [i];
                stages [i] = new VehicleMissionStage (
                    sequences [i].Number, performance.DeltaV, performance.Thrust, performance.WetMass,
                    performance.Isp * Engines.G0);
                var vacuum = i * stride < rated.Length ? rated [i * stride] : default;
                for (int j = 0; j < pressures.Length; j++) {
                    var rating = i * stride + j + 1 < rated.Length ? rated [i * stride + j + 1] : vacuum;
                    ratings [i * pressures.Length + j] = new VehicleMissionStageRating (
                        Share (rating.Thrust, vacuum.Thrust), Share (rating.ExhaustSpeed, vacuum.ExhaustSpeed));
                }
            }
            return stages;
        }

        static double Share (float rated, float vacuum)
        {
            return vacuum > 0f ? (double)rated / vacuum : 1;
        }

        // The area of an ellipse across the vehicle's bounding box
        static double FindFrontalArea (PartTree tree)
        {
            var (min, max) = tree.ComputeBoundingBoxAsmb ();
            var width = max.Y - min.Y;
            var depth = max.Z - min.Z;
            if (!(width > 0) || !(depth > 0))
                return 0;
            return Math.PI / 4 * width * depth;
        }
    }
}
