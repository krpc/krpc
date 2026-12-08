using System;

namespace KRPC.Service.Attributes
{
    /// <summary>
    /// A kRPC property. Applied to a property, or to a GetX or SetX extension method that
    /// adds a property to another service's class.
    /// </summary>
    [AttributeUsage (AttributeTargets.Property | AttributeTargets.Method)]
    public sealed class KRPCPropertyAttribute : Attribute
    {
        /// <summary>
        /// Whether the value can be null, both as the getter's return value and as the setter's
        /// argument.
        /// </summary>
        public bool Nullable { get; set; }

        /// <summary>
        /// Game scene(s) in which both accessors are available.
        /// </summary>
        public GameScene GameScene { get; set; }

        /// <summary>
        /// Game scene(s) in which the getter is available, in place of <see cref="GameScene"/>.
        /// </summary>
        public GameScene GetterGameScene { get; set; }

        /// <summary>
        /// Game scene(s) in which the setter is available, in place of <see cref="GameScene"/>.
        /// </summary>
        public GameScene SetterGameScene { get; set; }

        /// <summary>
        /// The id of the getter, which defaults to a hash of its name.
        /// </summary>
        public uint GetterId { get; set; }

        /// <summary>
        /// The id of the setter, which defaults to a hash of its name.
        /// </summary>
        public uint SetterId { get; set; }

        /// <summary>
        /// A kRPC property.
        /// </summary>
        public KRPCPropertyAttribute ()
        {
            GameScene = GameScene.Inherit;
            GetterGameScene = GameScene.Inherit;
            SetterGameScene = GameScene.Inherit;
        }
    }
}
