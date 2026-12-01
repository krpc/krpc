using System.Text;

namespace KRPC.Server
{
    /// <summary>
    /// A built-in message server that logs the settings its address leaves out.
    /// </summary>
    interface ISettingsText
    {
        /// <summary>
        /// Append the settings, each as <c>, key = value</c>, to a log line.
        /// </summary>
        void AppendSettings (StringBuilder text);
    }
}
