using System;

namespace KRPC.Service.Attributes
{
    /// <summary>
    /// A kRPC class.
    /// </summary>
    [AttributeUsage (AttributeTargets.Class)]
    public sealed class KRPCClassAttribute : Attribute, ITypeAttribute
    {
        /// <summary>
        /// Name of the service in which the class is declared.
        /// </summary>
        public string Service { get; set; }

        /// <summary>
        /// The id of the class, which defaults to a hash of its name.
        /// </summary>
        public uint Id { get; set; }

        /// <summary>
        /// Game scene(s) in which the class' members are available.
        /// </summary>
        public GameScene GameScene { get; set; }

        /// <summary>
        /// A kRPC class.
        /// </summary>
        public KRPCClassAttribute ()
        {
            GameScene = GameScene.Inherit;
        }
    }
}
