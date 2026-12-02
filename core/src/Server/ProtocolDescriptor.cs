using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Utils;

namespace KRPC.Server
{
    /// <summary>
    /// A protocol a game's servers can use. A game registers each protocol it offers with
    /// <see cref="Configuration.RegisterProtocol"/>.
    /// </summary>
    public abstract class ProtocolDescriptor
    {
        // The allowed origins text, by setting value
        readonly Dictionary<string, string> allowedOriginsTexts = new Dictionary<string, string> ();

        /// <summary>
        /// The id of the protocol, which names it in a settings file, e.g.
        /// <c>ProtocolBuffersOverTCP</c>.
        /// </summary>
        public abstract string Id { get; }

        /// <summary>
        /// The name of the protocol in a server window, e.g. <c>Protobuf over TCP/IP</c>.
        /// </summary>
        public abstract string DisplayName { get; }

        /// <summary>
        /// The name of a default server of the protocol, e.g. <c>TCP/IP Server</c>.
        /// </summary>
        public abstract string Name { get; }

        /// <summary>
        /// The settings of a server of the protocol, in the order a server window shows them.
        /// </summary>
        public abstract IList<Setting> Settings { get; }

        /// <summary>
        /// Whether a server window lists the server's clients.
        /// </summary>
        public virtual bool ListsClients {
            get { return true; }
        }

        /// <summary>
        /// The key of the setting holding the origins whose web pages may connect, or null
        /// for a protocol that does not check origins.
        /// </summary>
        public virtual string AllowedOriginsKey {
            get { return null; }
        }

        /// <summary>
        /// What allowing no origins means, e.g. <c>No web pages</c>.
        /// </summary>
        public virtual string NoOriginsText {
            get { return null; }
        }

        /// <summary>
        /// Create the server for the given settings. A setting they leave out takes its default.
        /// </summary>
        public abstract IMessageServer Create (IDictionary<string, string> settings);

        /// <summary>
        /// The setting with the given key.
        /// </summary>
        internal Setting GetSetting (string key)
        {
            return Settings.First (x => x.Key == key);
        }

        /// <summary>
        /// The value of a setting, or its default when the settings leave it out.
        /// </summary>
        public string Value (IDictionary<string, string> settings, string key)
        {
            return ValueOf (settings, GetSetting (key));
        }

        static string ValueOf (IDictionary<string, string> settings, Setting setting)
        {
            return settings.GetValueOrDefault (setting.Key, setting.Default);
        }

        /// <summary>
        /// The value of each setting, or its default when the settings leave it out. A key
        /// that is not a setting of the protocol is left out.
        /// </summary>
        public IDictionary<string, string> Values (IDictionary<string, string> settings)
        {
            return Settings.ToDictionary (x => x.Key, x => ValueOf (settings, x));
        }

        /// <summary>
        /// The error text of each setting whose value is not valid.
        /// </summary>
        public IList<string> Errors (IDictionary<string, string> settings)
        {
            return Settings.Where (x => !x.IsValid (ValueOf (settings, x)))
                .Select (x => x.ErrorText).ToList ();
        }

        /// <summary>
        /// The default value of each setting.
        /// </summary>
        internal IDictionary<string, string> Defaults ()
        {
            return Settings.ToDictionary (x => x.Key, x => x.Default);
        }

        /// <summary>
        /// The origins a server allows, as a server window shows them, or null if the
        /// protocol has no allowed origins setting. An invalid setting allows none, as the
        /// server then fails safe.
        /// </summary>
        public string AllowedOriginsText (IDictionary<string, string> settings)
        {
            if (AllowedOriginsKey == null)
                return null;
            // Cached, as a server window calls this every frame. Only the UI thread calls it,
            // so the cache takes no lock
            var setting = Value (settings, AllowedOriginsKey) ?? string.Empty;
            string text;
            if (!allowedOriginsTexts.TryGetValue (setting, out text)) {
                var origins = AllowedOrigins (settings);
                text = origins.None ? NoOriginsText : origins.ToString ();
                allowedOriginsTexts [setting] = text;
            }
            return text;
        }

        /// <summary>
        /// Log a warning for an invalid allowed origins setting of the named server.
        /// </summary>
        internal void LogInvalidAllowedOrigins (string server, IDictionary<string, string> settings)
        {
            if (AllowedOriginsKey == null)
                return;
            try {
                new KRPC.Server.AllowedOrigins (Value (settings, AllowedOriginsKey));
            } catch (ArgumentException e) {
                Logger.WriteLine ("Server '" + server + "' has invalid allowed origins, allowing none: " + e.Message, Logger.Severity.Warning);
            }
        }

        /// <summary>
        /// The origins whose web pages may connect. An invalid setting allows none.
        /// </summary>
        protected AllowedOrigins AllowedOrigins (IDictionary<string, string> settings)
        {
            var setting = Value (settings, AllowedOriginsKey);
            return new AllowedOrigins (KRPC.Server.AllowedOrigins.IsValid (setting) ? setting : null);
        }
    }
}
