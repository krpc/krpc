using System;
using UnityEngine;

namespace KRPC.UI
{
    /// <summary>
    /// A window of the server, as the other windows place themselves beside it and the addon
    /// saves it.
    /// </summary>
    public interface IWindow
    {
        /// <summary>
        /// Whether the window is shown.
        /// </summary>
        bool Visible { get; set; }

        /// <summary>
        /// The position and size of the window on the screen, in pixels from the top left.
        /// </summary>
        Rect Position { get; }

        /// <summary>
        /// Raised when the window is shown.
        /// </summary>
        event EventHandler OnShow;

        /// <summary>
        /// Raised when the window is hidden.
        /// </summary>
        event EventHandler OnHide;

        /// <summary>
        /// Raised as the player moves the window.
        /// </summary>
        event EventHandler<MovedEventArgs> OnMoved;

        /// <summary>
        /// Raised once the player stops moving the window.
        /// </summary>
        event EventHandler<MovedEventArgs> OnFinishMoving;
    }
}
