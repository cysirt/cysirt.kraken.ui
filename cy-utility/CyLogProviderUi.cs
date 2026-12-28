using System.Collections.Concurrent;

using cysirt.foundation;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Log provider of the log view: keeps the entries of all threads until the view takes them.
    /// </summary>
    internal sealed class CyLogProviderUi : ICyLogProvider
    {
        private readonly ConcurrentQueue<CyLogEntry> _entries = new();
        private volatile bool _disposed;

        public void Log(DateTimeOffset timestamp, CyLog.LogLevel logLevel, string? scope, string message)
        {
            // Empty sections structure the console and the log file only
            if (_disposed || logLevel == CyLog.LogLevel.Section && string.IsNullOrEmpty(message))
            {
                return;
            }

            _entries.Enqueue(new CyLogEntry(timestamp, logLevel, scope, message));
        }

        /// <summary>
        /// Takes the entries logged since the last call.
        /// </summary>
        public List<CyLogEntry> TakeEntries()
        {
            var entries = new List<CyLogEntry>();

            while (_entries.TryDequeue(out var entry))
            {
                entries.Add(entry);
            }

            return entries;
        }

        public void Dispose() => _disposed = true;
    }
}
