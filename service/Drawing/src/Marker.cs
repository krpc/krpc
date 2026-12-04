using KRPC.Service.Attributes;
using KRPC.SpaceCenter.Services;

namespace KRPC.Drawing
{
    /// <summary>
    /// The base class of map markers and navball markers.
    /// </summary>
    [KRPCClass (Service = "Drawing")]
    public abstract class Marker : Drawable
    {
        /// <summary>
        /// Create a marker. The derived class sets its game object and registers it with the
        /// draw addon.
        /// </summary>
        protected Marker (ReferenceFrame referenceFrame, bool visible)
        {
            ReferenceFrame = referenceFrame;
            Visible = visible;
        }

        /// <summary>
        /// The reference frame that the position or direction of the marker is in.
        /// </summary>
        [KRPCProperty]
        public ReferenceFrame ReferenceFrame { get; set; }

        /// <summary>
        /// The image that the marker is drawn with in place of its icon, or null to draw the
        /// icon.
        /// </summary>
        [KRPCProperty (Nullable = true)]
        public Image Image { get; set; }
    }
}
