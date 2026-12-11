using System.Collections.Generic;
using KRPC.Service.Attributes;
using KRPC.Service.Scanner;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// The getter or setter of a property.
    /// </summary>
    /// <remarks>
    /// See <see cref="KRPC.Services"/>.
    /// </remarks>
    [KRPCStruct (Service = "KRPC")]
    public struct AccessorInfo
    {
        internal AccessorInfo (ProcedureSignature procedure) : this ()
        {
            Procedure = procedure.Name;
            Id = procedure.Id;
            GameScenes = ProcedureInfo.GameScenesOf (procedure.GameScene);
            Deprecated = procedure.Deprecated;
            DeprecatedReason = procedure.DeprecatedReason;
            MultiTick = procedure.IsOperation;
            NotStreamable = !procedure.Streamable;
            RequiredMods = ProcedureInfo.RequiredModsOf (procedure.RequiredMods);
        }

        /// <summary>
        /// The name of the procedure, which a call gives, such as <c>Vessel_get_Name</c>.
        /// </summary>
        [KRPCProperty]
        public string Procedure { get; set; }

        /// <summary>
        /// The id of the procedure in its service.
        /// </summary>
        [KRPCProperty]
        public uint Id { get; set; }

        /// <summary>
        /// The game scenes the accessor is available in, or an empty list for every scene.
        /// </summary>
        [KRPCProperty]
        public IList<GameScene> GameScenes { get; set; }

        /// <summary>
        /// Whether the accessor is deprecated.
        /// </summary>
        [KRPCProperty]
        public bool Deprecated { get; set; }

        /// <summary>
        /// The reason the accessor is deprecated, or an empty string.
        /// </summary>
        [KRPCProperty]
        public string DeprecatedReason { get; set; }

        /// <summary>
        /// Whether a call of the accessor can run over several game ticks.
        /// </summary>
        [KRPCProperty]
        public bool MultiTick { get; set; }

        /// <summary>
        /// The mods the accessor requires.
        /// </summary>
        [KRPCProperty]
        public IList<ModRequirementInfo> RequiredMods { get; set; }

        /// <summary>
        /// Whether a stream cannot call the accessor.
        /// </summary>
        [KRPCProperty]
        public bool NotStreamable { get; set; }
    }
}
