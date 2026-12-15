using KRPC.Service.Attributes;

namespace KRPC.MechJeb
{
    /// <summary>
    /// A segment of a stage, over which the same engines burn.
    /// </summary>
    /// <remarks>
    /// MechJeb splits a stage where its thrust changes, such as when some of its engines run
    /// out of fuel.
    /// </remarks>
    [KRPCStruct (Service = "MechJeb")]
    public struct StageSegment
    {
        /// <summary>
        /// The number of the stage the segment is part of.
        /// </summary>
        [KRPCProperty]
        public int Stage { get; set; }

        /// <summary>
        /// The total burn time of the segments before this one, in seconds.
        /// </summary>
        [KRPCProperty]
        public double StartTime { get; set; }

        /// <summary>
        /// The burn time of the segment at full throttle, in seconds.
        /// </summary>
        [KRPCProperty]
        public double BurnTime { get; set; }

        /// <summary>
        /// The delta-v of the segment, in <unit>m/s</unit>.
        /// </summary>
        [KRPCProperty]
        public double DeltaV { get; set; }

        /// <summary>
        /// The specific impulse of the segment, in seconds.
        /// </summary>
        [KRPCProperty]
        public double SpecificImpulse { get; set; }

        /// <summary>
        /// The thrust of the segment at full throttle, in Newtons.
        /// </summary>
        [KRPCProperty]
        public double Thrust { get; set; }

        /// <summary>
        /// The time the engines take to reach full thrust, in seconds.
        /// </summary>
        [KRPCProperty]
        public double SpoolUpTime { get; set; }

        /// <summary>
        /// The mass of the vessel at the start of the segment, in kilograms.
        /// </summary>
        [KRPCProperty]
        public double StartMass { get; set; }

        /// <summary>
        /// The mass of the vessel at the end of the segment, in kilograms.
        /// </summary>
        [KRPCProperty]
        public double EndMass { get; set; }

        /// <summary>
        /// The mass the vessel drops just before the segment, in kilograms.
        /// </summary>
        [KRPCProperty]
        public double StagedMass { get; set; }

        /// <summary>
        /// The RCS delta-v at the start of the segment, in <unit>m/s</unit>.
        /// </summary>
        [KRPCProperty]
        public double RCSStartDeltaV { get; set; }

        /// <summary>
        /// The RCS delta-v at the end of the segment, in <unit>m/s</unit>.
        /// </summary>
        [KRPCProperty]
        public double RCSEndDeltaV { get; set; }

        /// <summary>
        /// The specific impulse of the RCS thrusters, in seconds.
        /// </summary>
        [KRPCProperty]
        public double RCSSpecificImpulse { get; set; }

        /// <summary>
        /// The thrust of the RCS thrusters, in Newtons.
        /// </summary>
        [KRPCProperty]
        public double RCSThrust { get; set; }

        /// <summary>
        /// The burn time of the RCS thrusters, in seconds.
        /// </summary>
        [KRPCProperty]
        public double RCSBurnTime { get; set; }

        /// <summary>
        /// The mass of the propellant available to the RCS thrusters, in kilograms.
        /// </summary>
        [KRPCProperty]
        public double RCSPropellantMass { get; set; }
    }
}
