using KRPC.KSA.Services;
using KRPC.Utils;

namespace KRPC.KSA.Utils
{
    /// <summary>
    /// The windows added by clients. ImGui is immediate mode, so the server draws every
    /// window each frame.
    /// </summary>
    public static class Windows
    {
        static readonly ClientOwnedObjects<Window> windows =
            new ClientOwnedObjects<Window> (x => x.Removed ());

        internal static int Count {
            get { return windows.Count; }
        }

        /// <summary>
        /// Add a window, owned by the calling client.
        /// </summary>
        internal static Window Add (Window window)
        {
            return windows.Add (window);
        }

        /// <summary>
        /// Remove a window the calling client added.
        /// </summary>
        internal static void Remove (Window window)
        {
            windows.ReleaseOwnedByCaller (window, "Window");
            ObjectSweep.Flush ();
        }

        /// <summary>
        /// Remove every window, or only those owned by the calling client.
        /// </summary>
        internal static void Clear (bool clientOnly)
        {
            windows.Clear (clientOnly);
            ObjectSweep.Flush ();
        }

        /// <summary>
        /// Draw the visible windows. Called by the server while the game draws its UI.
        /// </summary>
        public static void Draw ()
        {
            for (int i = 0; i < windows.Count; i++)
                windows [i].Draw ();
        }
    }
}
