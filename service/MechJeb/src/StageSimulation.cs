using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KRPC.Mods;
using KRPC.Service;

namespace KRPC.MechJeb
{
    /// <summary>
    /// The fuel flow simulation of the active vessel's MechJeb, which runs on a worker thread.
    /// </summary>
    static class StageSimulation
    {
        // MechJeb's masses are in tonnes, and its forces in kilonewtons
        const double kilo = 1000;

        // Ticks a call waits for a run. MechJeb starts one at most every 100 ms
        const int WaitTicks = 500;

        static Action<object> requestUpdate;
        static Func<object, double> vacuumTime;
        static Func<object, double> atmosphereTime;
        static Func<object, IEnumerable> vacuumStats;
        static Func<object, IEnumerable> atmosphereStats;

        static Func<object, int> stage;
        static Func<object, double> startTime;
        static Func<object, double> deltaTime;
        static Func<object, double> deltaV;
        static Func<object, double> isp;
        static Func<object, double> thrust;
        static Func<object, double> spoolUpTime;
        static Func<object, double> startMass;
        static Func<object, double> endMass;
        static Func<object, double> stagedMass;
        static Func<object, double> minRCSDeltaV;
        static Func<object, double> maxRCSDeltaV;
        static Func<object, double> rcsIsp;
        static Func<object, double> rcsThrust;
        static Func<object, double> rcsDeltaTime;
        static Func<object, double> rcsMass;

        internal static void Load ()
        {
            var module = Bindings.Type ("MuMech.MechJebModuleStageStats");
            requestUpdate = module.Method<Action<object>> ("RequestUpdate");
            vacuumTime = module.Getter<object, double> ("VacT");
            atmosphereTime = module.Getter<object, double> ("AtmoT");
            vacuumStats = module.Getter<object, IEnumerable> ("VacStats");
            atmosphereStats = module.Getter<object, IEnumerable> ("AtmoStats");
            var stats = Bindings.Type ("MechJebLib.FuelFlowSimulation.FuelStats");
            stage = stats.Getter<object, int> ("KSPStage");
            startTime = stats.Getter<object, double> ("StartTime");
            deltaTime = stats.Getter<object, double> ("DeltaTime");
            deltaV = stats.Getter<object, double> ("DeltaV");
            isp = stats.Getter<object, double> ("Isp");
            thrust = stats.Getter<object, double> ("Thrust");
            spoolUpTime = stats.Getter<object, double> ("SpoolUpTime");
            startMass = stats.Getter<object, double> ("StartMass");
            endMass = stats.Getter<object, double> ("EndMass");
            stagedMass = stats.Getter<object, double> ("StagedMass");
            minRCSDeltaV = stats.Getter<object, double> ("MinRcsDeltaV");
            maxRCSDeltaV = stats.Getter<object, double> ("MaxRcsDeltaV");
            rcsIsp = stats.Getter<object, double> ("RcsISP");
            rcsThrust = stats.Getter<object, double> ("RcsThrust");
            rcsDeltaTime = stats.Getter<object, double> ("RcsDeltaTime");
            rcsMass = stats.Getter<object, double> ("RcsMass");
        }

        static object Module {
            get { return MechJeb.Module ("MechJebModuleStageStats"); }
        }

        /// <summary>
        /// The result of a run that starts after the call.
        /// </summary>
        internal static Operation<StageStats> Read ()
        {
            return Operation.Of<StageStats> (ReadSteps ());
        }

        static IEnumerable<Step> ReadSteps ()
        {
            var calledAt = VesselState.Time;
            yield return Step.Until (() => IsCurrent (calledAt), WaitTicks, "MechJeb did not simulate the vessel");
            var module = Module;
            yield return Step.Return (new StageStats {
                UT = vacuumTime (module),
                Vacuum = Segments (vacuumStats (module)),
                Atmosphere = Segments (atmosphereStats (module))
            });
        }

        /// <summary>
        /// Whether the results are from a run that started after the given time. Asks for a run
        /// when they are not.
        /// </summary>
        static bool IsCurrent (double time)
        {
            // MechJeb stamps a run with its own clock, which advances once a tick. A run from
            // the tick of the call may predate a change made in that tick, such as staging, so
            // we ask for one only once the clock advances
            if (VesselState.Time <= time)
                return false;
            var module = Module;
            requestUpdate (module);
            // MechJeb publishes the two results separately
            var vacuum = vacuumTime (module);
            return vacuum > time && vacuum == atmosphereTime (module);
        }

        static IList<StageSegment> Segments (IEnumerable stats)
        {
            return stats.Cast<object> ().Select (ToSegment).ToList ();
        }

        static StageSegment ToSegment (object stats)
        {
            var segmentThrust = thrust (stats);
            return new StageSegment {
                Stage = stage (stats),
                StartTime = startTime (stats),
                BurnTime = deltaTime (stats),
                DeltaV = deltaV (stats),
                SpecificImpulse = isp (stats),
                Thrust = segmentThrust * kilo,
                // MechJeb divides by the thrust, which gives NaN for a segment with none
                SpoolUpTime = segmentThrust > 0 ? spoolUpTime (stats) : 0,
                StartMass = startMass (stats) * kilo,
                EndMass = endMass (stats) * kilo,
                StagedMass = stagedMass (stats) * kilo,
                RCSStartDeltaV = minRCSDeltaV (stats),
                RCSEndDeltaV = maxRCSDeltaV (stats),
                RCSSpecificImpulse = rcsIsp (stats),
                RCSThrust = rcsThrust (stats) * kilo,
                RCSBurnTime = rcsDeltaTime (stats),
                RCSPropellantMass = rcsMass (stats) * kilo
            };
        }
    }
}
