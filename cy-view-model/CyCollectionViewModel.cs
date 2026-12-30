using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

using cysirt.foundation;
using cysirt.kraken.core;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Collection page: runs the collection and shows its progress, log and result.
    /// </summary>
    internal sealed class CyCollectionViewModel : CyViewModel
    {
        private readonly CyLogProviderUi _logProvider;
        private readonly DispatcherTimer _timer;
        private readonly Stopwatch _stopwatch = new();

        private CancellationTokenSource? _cancellation;
        private CyCollectionState _state;
        private bool _outputRemoved;
        private CyLogFilter _logFilter;
        private int _step;
        private int _completed;
        private int _total;
        private string _statusTitle = "Ready to collect";
        private string _statusDetail = "Start the collection with the button below.";
        private string? _resultText;
        private CyResultSeverity _resultSeverity;

        public CyCollectionViewModel(CyLogProviderUi logProvider)
        {
            _logProvider = logProvider;

            // Log entries and elapsed time
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _timer.Tick += (_, _) => Update();

            LogView = CollectionViewSource.GetDefaultView(LogEntries);
            LogView.Filter = item => item is CyLogEntry entry && _logFilter switch
            {
                CyLogFilter.Warnings => entry.Level is CyLog.LogLevel.Warning or CyLog.LogLevel.Error,
                CyLogFilter.Errors => entry.Level == CyLog.LogLevel.Error,
                _ => true
            };

            CancelCommand = new CyRelayCommand(Cancel, () => _state == CyCollectionState.Running);
        }

        /// <summary>Raised when a collection ends.</summary>
        public event EventHandler? Finished;

        public ObservableCollection<CyLogEntry> LogEntries { get; } = [];

        /// <summary>Filtered by <see cref="LogFilter"/>.</summary>
        public ICollectionView LogView { get; }

        public CyLogFilter LogFilter
        {
            get => _logFilter;
            set
            {
                if (Set(ref _logFilter, value))
                {
                    LogView.Refresh();
                }
            }
        }

        public CyCollectionState State
        {
            get => _state;
            private set
            {
                if (Set(ref _state, value))
                {
                    OnPropertyChanged(nameof(IsRunning));
                    OnPropertyChanged(nameof(HasOutput));
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool IsRunning => _state is CyCollectionState.Running or CyCollectionState.Cancelling;

        /// <summary>A collection was started and its output folder exists: not after a cancel, which removes it.</summary>
        public bool HasOutput => _state != CyCollectionState.Ready && !_outputRemoved;

        /// <summary>Until the first step starts.</summary>
        public bool IsProgressIndeterminate => _total == 0;

        /// <summary>Finished steps in percent.</summary>
        public double Progress => _total > 0 ? 100.0 * _completed / _total : 0;

        public string StatusTitle
        {
            get => _statusTitle;
            private set => Set(ref _statusTitle, value);
        }

        public string StatusDetail
        {
            get => _statusDetail;
            private set => Set(ref _statusDetail, value);
        }

        /// <summary>Null until a collection ends.</summary>
        public string? ResultText
        {
            get => _resultText;
            private set => Set(ref _resultText, value);
        }

        public CyResultSeverity ResultSeverity
        {
            get => _resultSeverity;
            private set => Set(ref _resultSeverity, value);
        }

        public ICommand CancelCommand { get; }

        /// <summary>
        /// Runs the collection with its own log file and log levels.
        /// </summary>
        /// <param name="logFile">Null for none.</param>
        /// <param name="commandLine">Written to the log to document the settings.</param>
        public async Task RunAsync(ICyCoreConfiguration configuration, string? logFile, CyLog.LogLevel logLevels, string commandLine)
        {
            if (IsRunning)
            {
                return;
            }

            _logProvider.TakeEntries();
            LogEntries.Clear();
            ResultText = null;
            _step = _completed = _total = 0;
            _outputRemoved = false;
            OnProgressChanged();

            State = CyCollectionState.Running;
            StatusTitle = "Preparing the collection";
            _stopwatch.Restart();
            _timer.Start();
            UpdateDetail();

            CyLog.SetLogLevels(logLevels);

            using var process = Process.GetCurrentProcess();
            var priority = process.PriorityClass;

            ICyLogProvider? fileLogProvider = null;
            var result = CyCoreResult.NotCompleted;
            string? error = null;

            // Before the log file is opened: a cancel removes the log of the run as well
            var cleanup = CyCancelCleanup.Capture(configuration.OutputDirectory, logFile);

            try
            {
                if (logFile != null)
                {
                    try
                    {
                        fileLogProvider = CyLogProviderFile.Create(logFile);
                        CyLog.AddProvider(fileLogProvider);
                    }
                    catch (Exception e)
                    {
                        error = $"The log file \"{logFile}\" can't be created: {e.ToMessage()}";
                        return;
                    }
                }

                CyLog.Notice($"CYSIRT Kraken {CyApplication.Version}");
                CyLog.Information($"Settings as command line: {commandLine}");

                _cancellation = new CancellationTokenSource();
                configuration.Progress = new Progress<CyCoreProgress>(OnProgress);

                var core = CyCore.Create(configuration);
                var token = _cancellation.Token;

                try
                {
                    result = await Task.Run(() => core.InvokeAsync(token));
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    // Before the collection started
                    result = new CyCoreResult(false, 0, 0, Cancelled: true);
                }
                finally
                {
                    (core as IDisposable)?.Dispose();
                }
            }
            catch (Exception e)
            {
                CyLog.Error($"Collection failed (reason: \"{e.ToMessage()}\")");
            }
            finally
            {
                if (fileLogProvider != null)
                {
                    CyLog.RemoveProvider(fileLogProvider);
                    fileLogProvider.Dispose();
                }

                // The core removed the output, the log file and the output folder follow
                if (result.Cancelled)
                {
                    cleanup.Run();
                    _outputRemoved = true;
                    OnPropertyChanged(nameof(HasOutput));
                }

                // The core sets it for the whole process
                try
                {
                    process.PriorityClass = priority;
                }
                catch (Exception)
                {
                    // Keeps the priority of the collection
                }

                _cancellation?.Dispose();
                _cancellation = null;

                _timer.Stop();
                _stopwatch.Stop();
                Update();

                ShowResult(result, error);
                State = CyCollectionState.Finished;

                Finished?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Stops the collection within seconds; its output and log file are removed.
        /// </summary>
        public void Cancel()
        {
            if (_state != CyCollectionState.Running)
            {
                return;
            }

            _cancellation?.Cancel();

            State = CyCollectionState.Cancelling;
            StatusTitle = "Cancelling the collection";
            UpdateDetail();
        }

        // The "h" format would only show the hours of the last day
        private static string FormatDuration(TimeSpan duration) =>
            duration.TotalHours >= 1
                ? $"{(int)duration.TotalHours}:{duration.ToString(@"mm\:ss", CultureInfo.InvariantCulture)}"
                : duration.ToString(@"mm\:ss", CultureInfo.InvariantCulture);

        private void OnProgress(CyCoreProgress value)
        {
            if (!IsRunning)
            {
                return;
            }

            _total = value.Total;
            _completed = value.Completed;

            // Step of the running collector, otherwise the number of finished collectors
            _step = value.Running != null ? Math.Min(value.Completed + 1, value.Total) : value.Completed;

            if (_state == CyCollectionState.Running && value.Running != null)
            {
                StatusTitle = $"Collecting {value.Running}";
            }

            OnProgressChanged();
            UpdateDetail();
        }

        private void OnProgressChanged()
        {
            OnPropertyChanged(nameof(Progress));
            OnPropertyChanged(nameof(IsProgressIndeterminate));
        }

        private void Update()
        {
            foreach (var entry in _logProvider.TakeEntries())
            {
                LogEntries.Add(entry);
            }

            if (IsRunning)
            {
                UpdateDetail();
            }
        }

        private void UpdateDetail()
        {
            var elapsed = FormatDuration(_stopwatch.Elapsed);

            StatusDetail = _state == CyCollectionState.Cancelling
                ? $"Stopping and removing the collected data · elapsed {elapsed}"
                : _total > 0 ? $"Step {_step} of {_total} · elapsed {elapsed}" : $"Elapsed {elapsed}";
        }

        private void ShowResult(CyCoreResult result, string? error)
        {
            var duration = FormatDuration(_stopwatch.Elapsed);
            var steps = result.Succeeded + result.Failed;

            StatusDetail = $"Duration {duration}";

            if (error != null)
            {
                StatusTitle = "Collection not started";
                ResultSeverity = CyResultSeverity.Error;
                ResultText = error;
            }
            else if (result.Cancelled)
            {
                StatusTitle = "Collection cancelled";
                ResultSeverity = CyResultSeverity.Cancelled;
                ResultText = $"The collection was cancelled after {duration}. The collected data and the log file were removed.";
            }
            else if (!result.Completed)
            {
                StatusTitle = "Collection not completed";
                ResultSeverity = CyResultSeverity.Error;
                ResultText = "The collection didn't complete. The log shows the reason.";
            }
            else if (result.Failed > 0)
            {
                StatusTitle = "Collection finished";
                ResultSeverity = CyResultSeverity.Warning;
                ResultText = $"Collection finished in {duration}. {result.Failed} of {steps} steps failed, the log shows the reasons.";
            }
            else
            {
                StatusTitle = "Collection finished";
                ResultSeverity = CyResultSeverity.Success;
                ResultText = $"Collection finished in {duration}, all {steps} steps succeeded.";
            }
        }
    }
}
