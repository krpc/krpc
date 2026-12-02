#pragma warning disable 1591

using UnityEngine;

namespace KRPC.UI
{
    public sealed class Icons
    {
        /// <summary>
        /// Path to directory in GameData when icons are stored
        /// </summary>
        const string iconsPath = "kRPC/icons";

        static Icons instance;

        public static Icons Instance {
            get {
                if (instance == null) {
                    instance = new Icons ();
                }
                return instance;
            }
        }

        internal Texture2D ButtonDisconnectClient { get; private set; }

        internal Texture2D ButtonCloseWindow { get; private set; }

        public Texture2D ButtonExpand { get; private set; }

        public Texture2D ButtonCollapse { get; private set; }

        Icons ()
        {
            ButtonDisconnectClient = LoadTexture ("button-disconnect-client");
            ButtonCloseWindow = LoadTexture ("button-close-window");
            ButtonExpand = LoadTexture ("button-expand");
            ButtonCollapse = LoadTexture ("button-collapse");
        }

        /// <summary>
        /// Load an icon from the game database, by its file name without the extension.
        /// </summary>
        static Texture2D LoadTexture (string name)
        {
            var filepath = iconsPath + "/" + name;
            Utils.Logger.WriteLine ("Loading texture " + filepath);
            return GameDatabase.Instance.GetTexture (filepath, false);
        }
    }
}
