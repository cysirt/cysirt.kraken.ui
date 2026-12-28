using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Input;

using cysirt.foundation;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Settings page: log levels, process priority and about.
    /// </summary>
    internal sealed class CySettingsViewModel : CyViewModel
    {
        public const string Website = "https://cysirt.com";

        private CyLog.LogLevel _logLevels = CyLog.LogLevel.Information | CyLog.LogLevel.Warning | CyLog.LogLevel.Error | CyLog.LogLevel.Notice | CyLog.LogLevel.Section
#if DEBUG
            | CyLog.LogLevel.Debug
#endif
            ;

        private int _priorityIndex;

        public CySettingsViewModel()
        {
            OpenWebsiteCommand = new CyRelayCommand(() => Process.Start(new ProcessStartInfo(Website) { UseShellExecute = true })?.Dispose());
        }

        /// <summary>Default like the console.</summary>
        public CyLog.LogLevel LogLevels => _logLevels;

        public bool LogInformation
        {
            get => HasLevel(CyLog.LogLevel.Information);
            set => SetLevel(CyLog.LogLevel.Information, value);
        }

        public bool LogWarning
        {
            get => HasLevel(CyLog.LogLevel.Warning);
            set => SetLevel(CyLog.LogLevel.Warning, value);
        }

        public bool LogError
        {
            get => HasLevel(CyLog.LogLevel.Error);
            set => SetLevel(CyLog.LogLevel.Error, value);
        }

        public bool LogNotice
        {
            get => HasLevel(CyLog.LogLevel.Notice);
            set => SetLevel(CyLog.LogLevel.Notice, value);
        }

        public bool LogSection
        {
            get => HasLevel(CyLog.LogLevel.Section);
            set => SetLevel(CyLog.LogLevel.Section, value);
        }

        public bool LogDebug
        {
            get => HasLevel(CyLog.LogLevel.Debug);
            set => SetLevel(CyLog.LogLevel.Debug, value);
        }

        /// <summary>Selected priority: 0 normal, 1 idle, 2 high.</summary>
        public int PriorityIndex
        {
            get => _priorityIndex;
            set => Set(ref _priorityIndex, value);
        }

        public ProcessPriorityClass ProcessPriority => _priorityIndex switch
        {
            1 => ProcessPriorityClass.Idle,
            2 => ProcessPriorityClass.High,
            _ => ProcessPriorityClass.Normal
        };

        public string Version => $"Version {CyApplication.Version}";

        public ICommand OpenWebsiteCommand { get; }

        private bool HasLevel(CyLog.LogLevel level) => (_logLevels & level) != 0;

        private void SetLevel(CyLog.LogLevel level, bool value, [CallerMemberName] string? propertyName = null)
        {
            var logLevels = value ? _logLevels | level : _logLevels & ~level;

            if (Set(ref _logLevels, logLevels, nameof(LogLevels)))
            {
                OnPropertyChanged(propertyName);
            }
        }
    }
}
