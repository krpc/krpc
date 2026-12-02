using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using KRPC.Settings;
using Tomlet;
using Tomlet.Exceptions;
using Tomlet.Models;

namespace KRPC.KSA
{
    /// <summary>
    /// The TOML format of the server settings, kept in kRPC/settings.toml in the game's user
    /// folder, beside the game's own settings, so they apply to every save and survive updates
    /// of the mod.
    /// </summary>
    sealed class TomlSettings : ISettingsFormat
    {
        /// <summary>
        /// The path of the settings file.
        /// </summary>
        internal static string Path {
            get { return System.IO.Path.Combine (global::KSA.Constants.DocumentsFolderPath, "kRPC", "settings.toml"); }
        }

        public ISettingsReader Parse (string text)
        {
            try {
                return new TomlReader (new TomlParser ().Parse (text));
            } catch (TomlException e) {
                throw new FormatException (e.Message, e);
            }
        }

        public void Save (string path, Action<ISettingsWriter> write)
        {
            var toml = new StringBuilder ();
            toml.Append ("# kRPC for KSA server settings, also set from the kRPC window in game.\n\n");
            write (new TomlWriter (toml));
            File.WriteAllText (path, toml.ToString ());
        }

        sealed class TomlReader : ISettingsReader
        {
            readonly TomlTable table;

            public TomlReader (TomlTable table)
            {
                this.table = table;
            }

            public bool Contains (string key)
            {
                return table.ContainsKey (key);
            }

            public bool GetBoolean (string key)
            {
                return Get<TomlBoolean> (key).Value;
            }

            public uint GetUInt (string key)
            {
                return checked ((uint)Get<TomlLong> (key).Value);
            }

            public string GetString (string key)
            {
                return Get<TomlString> (key).Value;
            }

            public IList<string> GetStrings (string key)
            {
                // An entry that is not text is left out
                return Get<TomlArray> (key).OfType<TomlString> ().Select (x => x.Value).ToList ();
            }

            public Tuple<float, float, float, float> GetRect (string key)
            {
                var values = Get<TomlArray> (key).Select (x => float.Parse (x.StringValue, CultureInfo.InvariantCulture)).ToArray ();
                if (values.Length != 4)
                    throw new FormatException ();
                return Tuple.Create (values [0], values [1], values [2], values [3]);
            }

            public IList<ISettingsReader> GetTables (string key)
            {
                return Get<TomlArray> (key).Select (x => x is TomlTable t ? new TomlReader (t) : null).ToList<ISettingsReader> ();
            }

            public bool IsNumber (string key)
            {
                return table.GetValue (key) is TomlLong;
            }

            // Protocol settings are the server table's other entries, as numbers, text or true
            // or false
            public IEnumerable<KeyValuePair<string, string>> ProtocolSettings (ICollection<string> serverKeys)
            {
                foreach (var entry in table) {
                    if (serverKeys.Contains (entry.Key))
                        continue;
                    var value = entry.Value is TomlString || entry.Value is TomlLong || entry.Value is TomlBoolean ? entry.Value.StringValue : null;
                    yield return new KeyValuePair<string, string> (entry.Key, value);
                }
            }

            T Get<T> (string key) where T : TomlValue
            {
                return table.GetValue (key) as T ?? throw new FormatException ();
            }
        }

        sealed class TomlWriter : ISettingsWriter
        {
            readonly StringBuilder toml;

            public TomlWriter (StringBuilder toml)
            {
                this.toml = toml;
            }

            public void Comment (string text)
            {
                toml.Append ("# ").Append (text).Append ('\n');
            }

            public void BlankLine ()
            {
                toml.Append ('\n');
            }

            public void Write (string key, bool value)
            {
                toml.Append (key).Append (" = ").Append (value ? "true" : "false").Append ('\n');
            }

            public void Write (string key, uint value)
            {
                toml.Append (key).Append (" = ").Append (value.ToString (CultureInfo.InvariantCulture)).Append ('\n');
            }

            public void Write (string key, string value)
            {
                toml.Append (key).Append (" = ");
                AppendString (value);
                toml.Append ('\n');
            }

            public void Write (string key, IList<string> values)
            {
                toml.Append (key).Append (" = [");
                for (var i = 0; i < values.Count; i++) {
                    if (i > 0)
                        toml.Append (", ");
                    AppendString (values [i]);
                }
                toml.Append ("]\n");
            }

            public void Write (string key, Tuple<float, float, float, float> value)
            {
                var values = new [] { value.Item1, value.Item2, value.Item3, value.Item4 };
                toml.Append (key).Append (" = [")
                    .Append (string.Join (", ", values.Select (x => ((long)x).ToString (CultureInfo.InvariantCulture))))
                    .Append ("]\n");
            }

            // The tables come last, so each one's entries follow its header
            public ISettingsWriter AddTable (string key)
            {
                toml.Append ("\n[[").Append (key).Append ("]]\n");
                return this;
            }

            public void WriteProtocolSetting (string key, uint value)
            {
                Write (key, value);
            }

            public void WriteProtocolSetting (string key, string value)
            {
                Write (key, value);
            }

            void AppendString (string value)
            {
                toml.Append ('"');
                foreach (var c in value) {
                    if (c == '"' || c == '\\')
                        toml.Append ('\\').Append (c);
                    else if (c < ' ')
                        toml.Append ("\\u").Append (((int)c).ToString ("X4", CultureInfo.InvariantCulture));
                    else
                        toml.Append (c);
                }
                toml.Append ('"');
            }
        }
    }
}
