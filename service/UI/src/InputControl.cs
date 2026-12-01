using KRPC.Service.Attributes;
using UnityEngine;

namespace KRPC.UI
{
    /// <summary>
    /// The base class of dropdowns, input fields, sliders and toggles, which hold a value the
    /// user can change.
    /// </summary>
    [KRPCClass (Service = "UI")]
    public abstract class InputControl : Control
    {
        /// <summary>
        /// Create an input control.
        /// </summary>
        protected InputControl (GameObject gameObject, bool visible)
            : base (gameObject, visible)
        {
        }

        /// <summary>
        /// Whether the user has changed the control's value.
        /// </summary>
        /// <remarks>
        /// This property is set to true when the user changes the value, and not when a
        /// client sets it.
        /// A client script should reset the property to false in order to detect subsequent changes.
        /// </remarks>
        [KRPCProperty]
        public bool Changed { get; set; }
    }
}
