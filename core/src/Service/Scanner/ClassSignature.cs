using System;
using System.Collections.Specialized;
using KRPC.Mods;

namespace KRPC.Service.Scanner
{
    /// <summary>
    /// Signature information for a class, including class name and documentation.
    /// </summary>
    public sealed class ClassSignature : TypeSignature
    {
        /// <summary>
        /// Id of the service the class is in.
        /// </summary>
        internal uint ServiceId { get; private set; }

        /// <summary>
        /// Fully qualified name of the base class, or empty for none.
        /// </summary>
        public string Base {
            get { return BaseType == null ? string.Empty : AttributeUtils.GetClassServiceName (BaseType) + "." + BaseType.Name; }
        }

        /// <summary>
        /// The CLR type of the base class, or null for none.
        /// </summary>
        public Type BaseType { get; private set; }

        /// <summary>
        /// The game scenes the class is available in.
        /// </summary>
        internal GameScene GameScene { get; private set; }

        /// <summary>
        /// The mod integrations the class requires, or null if none.
        /// </summary>
        internal ModRequirement RequiredMods { get; private set; }

        /// <summary>
        /// Create a class signature, with the game scenes and mod integrations the scanner
        /// resolves for it
        /// </summary>
        internal ClassSignature (string serviceName, uint serviceId, Type classType, GameScene gameScene, ModRequirement requiredMods) :
            base (serviceName, classType)
        {
            ServiceId = serviceId;
            BaseType = TypeUtils.GetClassBase (classType);
            GameScene = gameScene;
            RequiredMods = requiredMods;
        }

        internal override void SerializeAfterId (OrderedDictionary result)
        {
            if (Base.Length > 0)
                result ["base"] = Base;
        }

        /// <summary>
        /// The values of the signature in a service definition.
        /// </summary>
        internal OrderedDictionary Serialize ()
        {
            var result = SerializeStart ();
            ServiceSignature.SerializeDeprecation (result, Deprecated, DeprecatedReason);
            return result;
        }
    }
}
