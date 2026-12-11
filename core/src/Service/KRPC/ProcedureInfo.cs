using System.Collections.Generic;
using System.Linq;
using KRPC.Mods;
using KRPC.Service.Attributes;
using KRPC.Service.Scanner;

namespace KRPC.Service.KRPC
{
    /// <summary>
    /// A procedure of a service, or a method or static method of a class.
    /// </summary>
    /// <remarks>
    /// See <see cref="KRPC.Services"/>.
    /// </remarks>
    [KRPCStruct (Service = "KRPC")]
    public struct ProcedureInfo
    {
        internal ProcedureInfo (ProcedureSignature procedure) : this ()
        {
            Name = procedure.MemberName;
            Procedure = procedure.Name;
            Id = procedure.Id;
            // The first parameter of a class's method is the instance. A service procedure
            // is also of kind Method
            var skip = procedure.Kind == ProcedureKind.Method && procedure.ClassName != null ? 1 : 0;
            Parameters = procedure.Parameters.Skip (skip).Select (x => new ParameterInfo (x)).ToList ();
            if (procedure.HasReturnType)
                ReturnType = new TypeInfo (procedure.ReturnSpec);
            GameScenes = GameScenesOf (procedure.GameScene);
            Documentation = procedure.Documentation;
            Deprecated = procedure.Deprecated;
            DeprecatedReason = procedure.DeprecatedReason;
            Internal = procedure.Internal;
            MultiTick = procedure.IsOperation;
            NotStreamable = !procedure.Streamable;
            RequiredMods = RequiredModsOf (procedure.RequiredMods);
        }

        static readonly GameScene[] allGameScenes = (GameScene[])System.Enum.GetValues (typeof (GameScene));

        /// <summary>
        /// The game scenes in a mask, or an empty list for every scene.
        /// </summary>
        internal static IList<GameScene> GameScenesOf (Service.GameScene scenes)
        {
            var result = new List<GameScene> ();
            if (scenes == Service.GameScene.All)
                return result;
            // Each scene of the enumeration is the bit of the mask at its value
            foreach (var scene in allGameScenes) {
                if (((int)scenes & (1 << (int)scene)) != 0)
                    result.Add (scene);
            }
            return result;
        }

        /// <summary>
        /// The mod requirements, one per group of mods of which one must be installed.
        /// </summary>
        internal static IList<ModRequirementInfo> RequiredModsOf (ModRequirement requirement)
        {
            if (requirement == null)
                return new List<ModRequirementInfo> ();
            return requirement.Names ().Select (x => new ModRequirementInfo (x)).ToList ();
        }

        /// <summary>
        /// The name of the member.
        /// </summary>
        [KRPCProperty]
        public string Name { get; set; }

        /// <summary>
        /// The name of the procedure, which a call gives, such as <c>Vessel_GetPosition</c>.
        /// </summary>
        [KRPCProperty]
        public string Procedure { get; set; }

        /// <summary>
        /// The id of the procedure in its service.
        /// </summary>
        [KRPCProperty]
        public uint Id { get; set; }

        /// <summary>
        /// The parameters, without the instance of a method.
        /// </summary>
        [KRPCProperty]
        public IList<ParameterInfo> Parameters { get; set; }

        /// <summary>
        /// The type of the return value, or <c>null</c> for none.
        /// </summary>
        [KRPCProperty]
        public TypeInfo? ReturnType { get; set; }

        /// <summary>
        /// The game scenes the procedure is available in, or an empty list for every scene.
        /// </summary>
        [KRPCProperty]
        public IList<GameScene> GameScenes { get; set; }

        /// <summary>
        /// The documentation, as XML.
        /// </summary>
        [KRPCProperty]
        public string Documentation { get; set; }

        /// <summary>
        /// Whether the procedure is deprecated.
        /// </summary>
        [KRPCProperty]
        public bool Deprecated { get; set; }

        /// <summary>
        /// The reason the procedure is deprecated, or an empty string.
        /// </summary>
        [KRPCProperty]
        public string DeprecatedReason { get; set; }

        /// <summary>
        /// Whether the procedure is for client libraries only.
        /// </summary>
        [KRPCProperty]
        public bool Internal { get; set; }

        /// <summary>
        /// Whether a call of the procedure can run over several game ticks.
        /// </summary>
        [KRPCProperty]
        public bool MultiTick { get; set; }

        /// <summary>
        /// The mods the procedure requires.
        /// </summary>
        [KRPCProperty]
        public IList<ModRequirementInfo> RequiredMods { get; set; }

        /// <summary>
        /// Whether a stream cannot call the procedure.
        /// </summary>
        [KRPCProperty]
        public bool NotStreamable { get; set; }
    }
}
