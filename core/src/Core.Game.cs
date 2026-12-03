using System.Linq;
using KRPC.Server;
using KRPC.Settings;
using KRPC.Utils;

namespace KRPC
{
    /// <summary>
    /// The start of the core in a game mod: its settings file, and the servers it runs while
    /// a game is loaded.
    /// </summary>
    public sealed partial class Core
    {
        /// <summary>
        /// Create a core, which becomes the current core. Loads the settings, and loads the
        /// servers when the file was read. The servers start once the game loads a game.
        /// </summary>
        public Core (SettingsStore settings)
        {
            Settings = settings;
            Configuration = settings.Configuration;
            Prompts = new UI.Prompts ();
            instance = this;
            connectionPrompt = new ConnectionPrompt (Configuration, Prompts, settings.Save);
            OnClientRequestingConnection += connectionPrompt.OnClientRequestingConnection;
            settings.Load ();
            OnSettingsLoaded ();
            ServerWindow = new UI.ServerWindow (this);
            Info = new UI.InfoModel (this);
        }

        /// <summary>
        /// The model of the server window.
        /// </summary>
        public UI.ServerWindow ServerWindow { get; private set; }

        /// <summary>
        /// The model of the info window.
        /// </summary>
        public UI.InfoModel Info { get; private set; }

        // Asks the player about each client while auto-accept is off
        readonly ConnectionPrompt connectionPrompt;

        /// <summary>
        /// The settings, and their file.
        /// </summary>
        public SettingsStore Settings { get; private set; }

        /// <summary>
        /// Whether a game is loaded, so that the servers can run. A game mod's servers do not
        /// run at the main menu.
        /// </summary>
        public bool InGame { get; private set; }

        /// <summary>
        /// Read the settings file again after a read that failed, as the player asked in the
        /// server window.
        /// </summary>
        public void RetrySettings ()
        {
            Settings.Retry ();
            OnSettingsLoaded ();
        }

        /// <summary>
        /// Replace a settings file that cannot be read with the defaults, as the player asked
        /// in the server window.
        /// </summary>
        public void UseDefaultSettings ()
        {
            Settings.UseDefaults ();
            OnSettingsLoaded ();
        }

        // A file that cannot be read gives no servers, until the player answers in the server
        // window. Once it is read, the servers start as at the start of a game
        void OnSettingsLoaded ()
        {
            if (Settings.ReadError != null)
                return;
            LoadServers ();
            if (InGame)
                AutoStart ();
        }

        /// <summary>
        /// Whether the game has a game loaded, given as it changes or on each frame. Entering
        /// a game starts the servers that are not running, if the settings ask for it, and
        /// leaving it stops them. A scene change within a game starts nothing.
        /// </summary>
        public void SetInGame (bool inGame)
        {
            if (inGame == InGame)
                return;
            if (inGame) {
                GameLoaded ();
                return;
            }
            InGame = false;
            Logger.WriteLine ("No game is loaded");
            if (AnyRunning) {
                Logger.WriteLine ("Stopping the server, as no game is loaded");
                StopAll ();
                // Now, as no frames end outside a game to close them
                UpdatePrompts ();
            }
        }

        // Close the prompts about clients that have left
        void UpdatePrompts ()
        {
            Prompts.Update ();
            connectionPrompt.Update ();
        }

        /// <summary>
        /// The game has loaded a save: a new game, or a save loaded from the main menu or
        /// within a game. Starts the servers that are not running, if the settings ask for it.
        /// </summary>
        public void GameLoaded ()
        {
            InGame = true;
            AutoStart ();
        }

        void AutoStart ()
        {
            if (Configuration.AutoStartServers && Servers.Any (server => !server.Running)) {
                Logger.WriteLine ("Auto-starting server");
                StartAll ();
            }
        }
    }
}
