using System;
using System.Collections.Generic;
using System.Linq;
using KRPC.Settings;

namespace KRPC.Test.Settings
{
    // Settings as values by key, and lists of tables by key
    sealed class TestSettingsTable : ISettingsReader, ISettingsWriter
    {
        public readonly Dictionary<string, object> Values = new Dictionary<string, object> ();
        public readonly Dictionary<string, List<TestSettingsTable>> Tables = new Dictionary<string, List<TestSettingsTable>> ();
        public readonly List<KeyValuePair<string, string>> Protocol = new List<KeyValuePair<string, string>> ();

        public bool Contains (string key)
        {
            return Values.ContainsKey (key) || Tables.ContainsKey (key);
        }

        public bool GetBoolean (string key)
        {
            return Get<bool> (key);
        }

        public uint GetUInt (string key)
        {
            return checked ((uint)Get<long> (key));
        }

        public string GetString (string key)
        {
            return Get<string> (key);
        }

        public IList<string> GetStrings (string key)
        {
            return Get<List<string>> (key);
        }

        public Tuple<float, float, float, float> GetRect (string key)
        {
            return Get<Tuple<float, float, float, float>> (key);
        }

        public IList<ISettingsReader> GetTables (string key)
        {
            return Tables [key].Cast<ISettingsReader> ().ToList ();
        }

        // The protocol settings that are numbers
        public readonly HashSet<string> Numbers = new HashSet<string> ();

        public bool IsNumber (string key)
        {
            return Numbers.Contains (key);
        }

        public IEnumerable<KeyValuePair<string, string>> ProtocolSettings (ICollection<string> serverKeys)
        {
            return Protocol;
        }

        T Get<T> (string key)
        {
            var value = Values [key];
            if (!(value is T))
                throw new FormatException ();
            return (T)value;
        }

        public void Comment (string text)
        {
        }

        public void BlankLine ()
        {
        }

        public void Write (string key, bool value)
        {
            Values [key] = value;
        }

        public void Write (string key, uint value)
        {
            Values [key] = (long)value;
        }

        public void Write (string key, string value)
        {
            Values [key] = value;
        }

        public void Write (string key, IList<string> values)
        {
            Values [key] = values.ToList ();
        }

        public void Write (string key, Tuple<float, float, float, float> value)
        {
            Values [key] = value;
        }

        public ISettingsWriter AddTable (string key)
        {
            if (!Tables.ContainsKey (key))
                Tables [key] = new List<TestSettingsTable> ();
            var table = new TestSettingsTable ();
            Tables [key].Add (table);
            return table;
        }

        // The kind of each protocol setting written, as the key and the value's type
        public readonly List<string> ProtocolKinds = new List<string> ();

        public void WriteProtocolSetting (string key, uint value)
        {
            Protocol.Add (new KeyValuePair<string, string> (key, value.ToString (System.Globalization.CultureInfo.InvariantCulture)));
            ProtocolKinds.Add (key + ": number");
        }

        public void WriteProtocolSetting (string key, string value)
        {
            Protocol.Add (new KeyValuePair<string, string> (key, value));
            ProtocolKinds.Add (key + ": text");
        }
    }

    // Parses any text as the next settings, or fails to parse with none
    sealed class TestSettingsFormat : ISettingsFormat
    {
        public TestSettingsTable Next { get; set; }

        public TestSettingsTable Saved { get; private set; }

        public ISettingsReader Parse (string text)
        {
            if (Next == null)
                throw new FormatException ();
            return Next;
        }

        public void Save (string path, Action<ISettingsWriter> write)
        {
            var table = new TestSettingsTable ();
            write (table);
            System.IO.File.WriteAllText (path, "saved");
            Saved = table;
        }
    }
}
