using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

using cysirt.foundation;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Main window: navigation, pages and the commands of the command bar.
    /// </summary>
    internal sealed class CyMainViewModel : CyViewModel
    {
        private const string CopyText = "Copy command line";

        private readonly DispatcherTimer _copiedTimer;

        private CyPage _page;
        private string _copyCommandLineText = CopyText;
        private string? _lastOutputFolder;

        public CyMainViewModel(CyLogProviderUi logProvider)
        {
            Collection = new CyCollectionViewModel(logProvider);
            Collection.PropertyChanged += OnCollectionChanged;

            _copiedTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _copiedTimer.Tick += (_, _) =>
            {
                _copiedTimer.Stop();
                CopyCommandLineText = CopyText;
            };

            StartCommand = new CyRelayCommand(() => _ = StartAsync(), () => !IsRunning);
            CopyCommandLineCommand = new CyRelayCommand(CopyCommandLine);
            OpenOutputFolderCommand = new CyRelayCommand(OpenOutputFolder);
            RestartAsAdministratorCommand = new CyRelayCommand(RestartAsAdministrator, () => !IsRunning);
        }

        public CyDataSetsViewModel DataSets { get; } = new();

        public CyOutputViewModel Output { get; } = new();

        public CyCollectionViewModel Collection { get; }

        public CySettingsViewModel Settings { get; } = new();

        public CyPage Page
        {
            get => _page;
            set
            {
                if (Set(ref _page, value))
                {
                    OnPropertyChanged(nameof(CurrentPage));
                }
            }
        }

        /// <summary>View model of the selected page.</summary>
        public object CurrentPage => _page switch
        {
            CyPage.Output => Output,
            CyPage.Collection => Collection,
            CyPage.Settings => Settings,
            _ => DataSets
        };

        public bool IsAdministrator { get; } = CyPrivileges.IsAdministrator();

        public bool IsRunning => Collection.IsRunning;

        /// <summary>Settings cannot change during a collection.</summary>
        public bool CanEdit => !IsRunning;

        public string CopyCommandLineText
        {
            get => _copyCommandLineText;
            private set => Set(ref _copyCommandLineText, value);
        }

        public ICommand StartCommand { get; }

        public ICommand CopyCommandLineCommand { get; }

        public ICommand OpenOutputFolderCommand { get; }

        public ICommand RestartAsAdministratorCommand { get; }

        // Shows the first page with an error
        private bool Validate()
        {
            var dataSets = DataSets.Validate();
            var output = Output.Validate();

            if (!dataSets)
            {
                Page = CyPage.DataSets;
            }
            else if (!output)
            {
                Page = CyPage.Output;
            }

            return dataSets && output;
        }

        private async Task StartAsync()
        {
            if (IsRunning || !Validate())
            {
                return;
            }

            var commandLine = CyCommandLine.Format(CyCommandLine.Build(DataSets, Output, Settings));
            var configuration = CyCollectConfiguration.Build(DataSets, Output, Settings);
            var logFile = Output.LogFileEnabled ? Path.GetFullPath(Output.LogFile) : null;

            _lastOutputFolder = configuration.OutputDirectory;
            Page = CyPage.Collection;

            await Collection.RunAsync(configuration, logFile, Settings.LogLevels, commandLine);

            // The next collection gets its own folder
            Output.RenewDefaultOutputFolder();
        }

        private void CopyCommandLine()
        {
            if (!Validate())
            {
                return;
            }

            try
            {
                Clipboard.SetText(CyCommandLine.Format(CyCommandLine.Build(DataSets, Output, Settings)));

                CopyCommandLineText = "Copied";
                _copiedTimer.Stop();
                _copiedTimer.Start();
            }
            catch (Exception e)
            {
                // The clipboard can be locked by another application
                CyLog.Warning($"Copying the command line failed (reason: \"{e.ToMessage()}\")");
            }
        }

        private void OpenOutputFolder()
        {
            var folder = _lastOutputFolder ?? Output.OutputFolder;

            if (!Directory.Exists(folder))
            {
                return;
            }

            Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { folder } })?.Dispose();
        }

        private void RestartAsAdministrator()
        {
            try
            {
                if (CyElevation.RestartAsAdministrator())
                {
                    Application.Current.Shutdown();
                }
            }
            catch (Exception e)
            {
                MessageBox.Show($"CYSIRT Kraken can't be restarted as administrator: {e.ToMessage()}", "CYSIRT Kraken", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnCollectionChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CyCollectionViewModel.IsRunning))
            {
                OnPropertyChanged(nameof(IsRunning));
                OnPropertyChanged(nameof(CanEdit));
            }
        }
    }
}
