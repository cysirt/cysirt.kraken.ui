using System.Globalization;

using cysirt.foundation;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Entry of the log view.
    /// </summary>
    internal sealed class CyLogEntry(DateTimeOffset timestamp, CyLog.LogLevel level, string? scope, string message)
    {
        public CyLog.LogLevel Level { get; } = level;

        /// <summary>Local time, the log file has UTC.</summary>
        public string Time { get; } = timestamp.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);

        /// <summary>E.g. "[process]".</summary>
        public string? Scope { get; } = scope != null ? $"[{scope}]" : null;

        public string Message { get; } = message;

        /// <summary>Symbol of the icon font.</summary>
        public string Glyph => Level switch
        {
            CyLog.LogLevel.Warning => "",
            CyLog.LogLevel.Error => "",
            _ => ""
        };
    }
}
