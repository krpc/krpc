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
        /// The game scenes the class is available in.
        /// </summary>
        internal GameScene GameScene { get; private set; }

        /// <summary>
        /// The mod integrations the class requires, or null if none.
        /// </summary>
        internal ModRequirement RequiredMods { get; private set; }

        /// <summary>
        /// Create a class signature, inheriting the game scenes and mod integrations of its
        /// service
        /// </summary>
        internal ClassSignature (string serviceName, Type classType, GameScene serviceGameScene, ModRequirement serviceRequiredMods) :
            base (serviceName, classType)
        {
            GameScene = AttributeUtils.GetClassGameScene (classType, serviceGameScene);
            RequiredMods = AttributeUtils.GetRequiredMod (classType, serviceRequiredMods);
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
