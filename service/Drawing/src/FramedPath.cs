using KRPC.Service.Attributes;
using KRPC.SpaceCenter.Services;

namespace KRPC.Drawing
{
    /// <summary>
    /// The base class of arcs, circles, lines, polygons and polylines, whose points are positions
    /// in a reference frame.
    /// </summary>
    [KRPCClass (Service = "Drawing")]
    public abstract class FramedPath : Path
    {
        /// <summary>
        /// Whether the path can be drawn.
        /// </summary>
        protected override bool CanBeDrawn {
            get { return CanBeDrawnIn (ReferenceFrame); }
        }

        /// <summary>
        /// The reference frame for the positions of the object.
        /// </summary>
        [KRPCProperty]
        public ReferenceFrame ReferenceFrame { get; set; }
    }
}
