using KRPC.Service.Attributes;

namespace KRPC.KSA.Services
{
    /// <summary>
    /// The base class of dropdowns, input fields, sliders and toggles, which hold a value the
    /// player can change.
    /// </summary>
    [KRPCClass (Service = "KSA")]
    public abstract class InputWidget : Widget
    {
        /// <summary>
        /// Create an input widget.
        /// </summary>
        protected InputWidget (bool visible) : base (visible)
        {
        }

        /// <summary>
        /// Whether the player has changed the widget's value.
        /// </summary>
        /// <remarks>
        /// A change sets this to <c>true</c>, and it stays <c>true</c> until set to
        /// <c>false</c>. Setting the value from a client leaves it unchanged.
        /// </remarks>
        [KRPCProperty]
        public bool Changed { get; set; }
    }
}
