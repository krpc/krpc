using System;
using System.Collections.Generic;

namespace KRPC.Settings
{
    /// <summary>
    /// A setting kept in the settings file, by its key as in the TOML file.
    /// </summary>
    abstract class StoredSetting
    {
        protected StoredSetting (string key, string comment, bool startsGroup)
        {
            Key = key;
            Comment = comment;
            StartsGroup = startsGroup;
        }

        /// <summary>
        /// The key, such as <c>auto_start</c>.
        /// </summary>
        public string Key { get; private set; }

        /// <summary>
        /// The comment written before the setting, or null.
        /// </summary>
        public string Comment { get; private set; }

        /// <summary>
        /// Whether a blank line comes before the setting, to start a group.
        /// </summary>
        public bool StartsGroup { get; private set; }

        /// <summary>
        /// Set the setting from the file. One that is missing or does not convert keeps its
        /// value.
        /// </summary>
        public abstract void Read (ISettingsReader reader, Configuration config);

        /// <summary>
        /// Write the setting to the file.
        /// </summary>
        public abstract void Write (ISettingsWriter writer, Configuration config);
    }

    /// <summary>
    /// A setting of type <typeparamref name="T"/>.
    /// </summary>
    class StoredSetting<T> : StoredSetting
    {
        readonly Func<ISettingsReader, Func<string, T>> read;
        readonly Action<ISettingsWriter, string, T> write;

        public StoredSetting (string key, Func<Configuration, T> get, Action<Configuration, T> set,
            Func<ISettingsReader, Func<string, T>> read, Action<ISettingsWriter, string, T> write,
            string comment, bool startsGroup)
            : base (key, comment, startsGroup)
        {
            Get = get;
            Set = set;
            this.read = read;
            this.write = write;
        }

        /// <summary>
        /// The value of the setting.
        /// </summary>
        public Func<Configuration, T> Get { get; private set; }

        /// <summary>
        /// Set the value of the setting.
        /// </summary>
        public Action<Configuration, T> Set { get; private set; }

        public override void Read (ISettingsReader reader, Configuration config)
        {
            Set (config, Bound (SettingsStore.Get (reader, Key, Get (config), read (reader))));
        }

        public override void Write (ISettingsWriter writer, Configuration config)
        {
            write (writer, Key, Get (config));
        }

        protected virtual T Bound (T value)
        {
            return value;
        }
    }

    /// <summary>
    /// A whole number setting, from <see cref="Min"/> to <see cref="Max"/>.
    /// </summary>
    sealed class NumberSetting : StoredSetting<uint>
    {
        public NumberSetting (string key, Func<Configuration, uint> get, Action<Configuration, uint> set,
            uint min, uint max, string comment, bool startsGroup)
            : base (key, get, set, x => x.GetUInt, (x, k, value) => x.Write (k, value), comment, startsGroup)
        {
            Min = min;
            Max = max;
        }

        /// <summary>
        /// The least value.
        /// </summary>
        public uint Min { get; private set; }

        /// <summary>
        /// The greatest value.
        /// </summary>
        public uint Max { get; private set; }

        /// <summary>
        /// The value, held from <see cref="Min"/> to <see cref="Max"/>.
        /// </summary>
        public uint Clamp (uint value)
        {
            return Math.Max (Min, Math.Min (Max, value));
        }

        protected override uint Bound (uint value)
        {
            return Clamp (value);
        }
    }

    /// <summary>
    /// The settings every server shares, in the order of the settings file.
    /// </summary>
    static class StoredSettings
    {
        public static readonly StoredSetting<bool> AutoStartServers = Toggle (
            "auto_start", x => x.AutoStartServers, (x, v) => x.AutoStartServers = v);
        public static readonly StoredSetting<bool> AutoAcceptConnections = Toggle (
            "auto_accept_connections", x => x.AutoAcceptConnections, (x, v) => x.AutoAcceptConnections = v);
        public static readonly StoredSetting<bool> ConfirmRemoveClient = Toggle (
            "confirm_remove_client", x => x.ConfirmRemoveClient, (x, v) => x.ConfirmRemoveClient = v);
        public static readonly StoredSetting<bool> PauseServerWithGame = Toggle (
            "pause_server_with_game", x => x.PauseServerWithGame, (x, v) => x.PauseServerWithGame = v);
        public static readonly StoredSetting<bool> AdaptiveRateControl = Toggle (
            "adaptive_rate_control", x => x.AdaptiveRateControl, (x, v) => x.AdaptiveRateControl = v,
            "Rate control. Times are in microseconds, and the frame rate in frames per second", true);
        public static readonly NumberSetting TargetFrameRate = new NumberSetting (
            "target_frame_rate", x => x.TargetFrameRate, (x, v) => x.TargetFrameRate = v,
            Configuration.TargetFrameRateMin, Configuration.TargetFrameRateMax, null, false);
        public static readonly NumberSetting MaxTimePerFrame = new NumberSetting (
            "max_time_per_frame", x => x.MaxTimePerFrame, (x, v) => x.MaxTimePerFrame = v,
            Configuration.MaxTimePerFrameMin, Configuration.MaxTimePerFrameMax, null, false);
        public static readonly NumberSetting MaxCallWait = new NumberSetting (
            "max_call_wait", x => x.MaxCallWait, (x, v) => x.MaxCallWait = v, 0, uint.MaxValue, null, false);
        public static readonly NumberSetting TickHoldTimeout = new NumberSetting (
            "tick_hold_timeout", x => x.TickHoldTimeout, (x, v) => x.TickHoldTimeout = v, 0, uint.MaxValue, null, false);
        public static readonly StoredSetting<bool> VerboseErrors = Toggle (
            "verbose_errors", x => x.VerboseErrors, (x, v) => x.VerboseErrors = v, null, true);
        public static readonly StoredSetting<bool> DebugLogging = Toggle (
            "debug_logging", x => x.DebugLogging, (x, v) => x.DebugLogging = v);
        public static readonly StoredSetting<string> HiddenProblems = new StoredSetting<string> (
            "hidden_problems", x => x.HiddenProblems, (x, v) => x.HiddenProblems = v,
            x => x.GetString, (x, key, value) => x.Write (key, value),
            "The digest of the problems the player chose not to be shown again", false);
        public static readonly StoredSetting<bool> MainWindowVisible = Toggle (
            "main_window_visible", x => x.MainWindowVisible, (x, v) => x.MainWindowVisible = v);
        public static readonly StoredSetting<bool> InfoWindowVisible = Toggle (
            "info_window_visible", x => x.InfoWindowVisible, (x, v) => x.InfoWindowVisible = v);
        public static readonly StoredSetting<bool> SettingsWindowVisible = Toggle (
            "settings_window_visible", x => x.SettingsWindowVisible, (x, v) => x.SettingsWindowVisible = v);
        public static readonly StoredSetting<Tuple<float, float, float, float>> MainWindowPosition = Rect (
            "main_window_rect", x => x.MainWindowPosition, (x, v) => x.MainWindowPosition = v,
            "Window (x, y, width, height) in pixels, with a zero width for the default");
        public static readonly StoredSetting<Tuple<float, float, float, float>> InfoWindowPosition = Rect (
            "info_window_rect", x => x.InfoWindowPosition, (x, v) => x.InfoWindowPosition = v, null);
        public static readonly StoredSetting<Tuple<float, float, float, float>> SettingsWindowPosition = Rect (
            "settings_window_rect", x => x.SettingsWindowPosition, (x, v) => x.SettingsWindowPosition = v, null);

        /// <summary>
        /// Every setting, in order. The servers and the expanded servers follow them.
        /// </summary>
        public static readonly IList<StoredSetting> All = new StoredSetting [] {
            AutoStartServers, AutoAcceptConnections, ConfirmRemoveClient, PauseServerWithGame,
            AdaptiveRateControl, TargetFrameRate, MaxTimePerFrame, MaxCallWait, TickHoldTimeout,
            VerboseErrors, DebugLogging, HiddenProblems, MainWindowVisible, InfoWindowVisible,
            SettingsWindowVisible, MainWindowPosition, InfoWindowPosition, SettingsWindowPosition
        };

        static StoredSetting<bool> Toggle (string key, Func<Configuration, bool> get, Action<Configuration, bool> set,
            string comment = null, bool startsGroup = false)
        {
            return new StoredSetting<bool> (key, get, set, x => x.GetBoolean, (x, k, value) => x.Write (k, value), comment, startsGroup);
        }

        static StoredSetting<Tuple<float, float, float, float>> Rect (
            string key, Func<Configuration, Tuple<float, float, float, float>> get,
            Action<Configuration, Tuple<float, float, float, float>> set, string comment)
        {
            return new StoredSetting<Tuple<float, float, float, float>> (
                key, get, set, x => x.GetRect, (x, k, value) => x.Write (k, value), comment, false);
        }
    }
}
