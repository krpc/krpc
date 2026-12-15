using System.Collections.Generic;
using KRPC.Service.Attributes;

namespace KRPC.MechJeb
{
    /// <summary>
    /// The stages of the vessel, from MechJeb's fuel flow simulation.
    /// </summary>
    /// <remarks>
    /// Each list is in ascending stage order, so the last segment is the next to burn. The two
    /// lists can split a stage differently.
    /// </remarks>
    [KRPCStruct (Service = "MechJeb")]
    public struct StageStats
    {
        /// <summary>
        /// The universal time the simulation started at, in seconds.
        /// </summary>
        [KRPCProperty]
        public double UT { get; set; }

        /// <summary>
        /// The segments in a vacuum.
        /// </summary>
        [KRPCProperty]
        public IList<StageSegment> Vacuum { get; set; }

        /// <summary>
        /// The segments in the atmosphere that MechJeb's delta-v window sets, by default that
        /// at the vessel's altitude.
        /// </summary>
        [KRPCProperty]
        public IList<StageSegment> Atmosphere { get; set; }
    }
}
