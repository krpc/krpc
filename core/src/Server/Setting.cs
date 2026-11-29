using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;

namespace KRPC.Server
{
    /// <summary>
    /// A setting of a server, as its protocol defines it.
    /// </summary>
    public sealed class Setting
    {
        readonly Func<string, bool> validate;

        Setting (string key, string label, SettingKind kind, string defaultValue, int maxLength,
                 Func<string, bool> validator, string errorText,
                 IList<string> options = null, IList<string> optionNames = null)
        {
            Key = key;
            Label = label;
            Kind = kind;
            Default = defaultValue;
            MaxLength = maxLength;
            validate = validator;
            ErrorText = errorText;
            Options = options;
            OptionNames = optionNames ?? options;
        }

        /// <summary>
        /// The key of the setting in a server's settings, e.g. <c>tcpip_port</c>.
        /// </summary>
        public string Key { get; private set; }

        /// <summary>
        /// The label of the setting in a server window, e.g. <c>Port</c>.
        /// </summary>
        public string Label { get; private set; }

        /// <summary>
        /// How the setting is edited.
        /// </summary>
        public SettingKind Kind { get; private set; }

        /// <summary>
        /// The value of the setting when a server's settings leave it out.
        /// </summary>
        public string Default { get; private set; }

        /// <summary>
        /// The most characters the value takes.
        /// </summary>
        public int MaxLength { get; private set; }

        /// <summary>
        /// The error a server window shows for a value that is not valid.
        /// </summary>
        public string ErrorText { get; private set; }

        /// <summary>
        /// The values of a choice, or null for another kind of setting.
        /// </summary>
        public IList<string> Options { get; private set; }

        /// <summary>
        /// The name a server window shows for each value of a choice, or null for another
        /// kind of setting.
        /// </summary>
        public IList<string> OptionNames { get; private set; }

        /// <summary>
        /// Whether a value of the setting is valid.
        /// </summary>
        public bool IsValid (string value)
        {
            return value != null && validate (value);
        }

        /// <summary>
        /// An IP address setting, in dot-decimal notation.
        /// </summary>
        public static Setting Address (string key, string defaultValue)
        {
            return new Setting (
                key, "Address", SettingKind.Address, defaultValue, 15,
                value => IPAddress.TryParse (value, out _),
                "Invalid IP address. Must be in dot-decimal notation, e.g. \"192.168.1.0\"");
        }

        /// <summary>
        /// A TCP/IP port setting.
        /// </summary>
        public static Setting Port (string key, ushort defaultValue)
        {
            return new Setting (
                key, "Port", SettingKind.Integer, defaultValue.ToString (CultureInfo.InvariantCulture), 5,
                value => ushort.TryParse (value, NumberStyles.None, CultureInfo.InvariantCulture, out _),
                "Port must be between 0 and 65535");
        }

        /// <summary>
        /// A whole number setting, from <paramref name="min"/> to <paramref name="max"/>.
        /// </summary>
        public static Setting Integer (string key, string label, uint defaultValue, uint min, uint max, string errorText)
        {
            var maxLength = max.ToString (CultureInfo.InvariantCulture).Length;
            return new Setting (
                key, label, SettingKind.Integer, defaultValue.ToString (CultureInfo.InvariantCulture), maxLength,
                value => uint.TryParse (value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
                    number >= min && number <= max,
                errorText);
        }

        /// <summary>
        /// A text setting.
        /// </summary>
        public static Setting Text (string key, string label, string defaultValue, int maxLength,
                                    Func<string, bool> validator, string errorText)
        {
            return new Setting (key, label, SettingKind.Text, defaultValue, maxLength, validator, errorText);
        }

        /// <summary>
        /// A choice of one of <paramref name="options"/>, shown by the names in
        /// <paramref name="optionNames"/>, or by the values themselves when it is null.
        /// </summary>
        public static Setting Choice (string key, string label, string defaultValue,
                                      IList<string> options, IList<string> optionNames = null)
        {
            return new Setting (
                key, label, SettingKind.Choice, defaultValue, options.Max (x => x.Length),
                options.Contains, label + " must be one of " + string.Join (", ", options.ToArray ()),
                options, optionNames);
        }
    }
}
