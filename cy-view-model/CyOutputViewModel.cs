using System.IO;
using System.Windows.Input;

using Microsoft.Win32;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Output page: output folder, format and log file.
    /// </summary>
    internal sealed class CyOutputViewModel : CyViewModel
    {
        public const string LogFileName = "kraken.log";

        private string _defaultOutputFolder;
        private string _outputFolder;
        private bool _sqlite = true;
        private int _jsonIndex;
        private bool _compressed;
        private bool _logFileEnabled = true;
        private string _logFile;
        private string? _outputFolderError;
        private string? _formatError;
        private string? _logFileError;

        public CyOutputViewModel()
        {
            _defaultOutputFolder = _outputFolder = CreateDefaultOutputFolder();
            _logFile = Path.Combine(_outputFolder, LogFileName);

            BrowseOutputFolderCommand = new CyRelayCommand(BrowseOutputFolder);
            BrowseLogFileCommand = new CyRelayCommand(BrowseLogFile);
        }

        /// <summary>The log file follows if it is in the output folder.</summary>
        public string OutputFolder
        {
            get => _outputFolder;
            set
            {
                var previous = _outputFolder;

                if (Set(ref _outputFolder, value))
                {
                    OutputFolderError = null;

                    if (string.Equals(_logFile, Path.Combine(previous, LogFileName), StringComparison.OrdinalIgnoreCase))
                    {
                        LogFile = Path.Combine(value, LogFileName);
                    }
                }
            }
        }

        /// <summary>All data sets in one SQLite database.</summary>
        public bool Sqlite
        {
            get => _sqlite;
            set
            {
                if (Set(ref _sqlite, value))
                {
                    FormatError = null;
                }
            }
        }

        /// <summary>JSON: 0 none, 1 one file, 2 one file per data set.</summary>
        public int JsonIndex
        {
            get => _jsonIndex;
            set
            {
                if (Set(ref _jsonIndex, value))
                {
                    FormatError = null;
                }
            }
        }

        /// <summary>Zips the files of the formats.</summary>
        public bool Compressed
        {
            get => _compressed;
            set => Set(ref _compressed, value);
        }

        public bool LogFileEnabled
        {
            get => _logFileEnabled;
            set
            {
                if (Set(ref _logFileEnabled, value))
                {
                    LogFileError = null;
                }
            }
        }

        public string LogFile
        {
            get => _logFile;
            set
            {
                if (Set(ref _logFile, value))
                {
                    LogFileError = null;
                }
            }
        }

        public string? OutputFolderError
        {
            get => _outputFolderError;
            private set => Set(ref _outputFolderError, value);
        }

        public string? FormatError
        {
            get => _formatError;
            private set => Set(ref _formatError, value);
        }

        public string? LogFileError
        {
            get => _logFileError;
            private set => Set(ref _logFileError, value);
        }

        public ICommand BrowseOutputFolderCommand { get; }

        public ICommand BrowseLogFileCommand { get; }

        /// <summary>
        /// The values of "--output-format", e.g. "sqlite", "compressed".
        /// </summary>
        public IReadOnlyList<string> GetOutputFormats()
        {
            var formats = new List<string>();

            if (Sqlite)
            {
                formats.Add(CyCommandLine.OutputFormat.Sqlite);
            }

            if (JsonIndex > 0)
            {
                formats.Add(JsonIndex == 1 ? CyCommandLine.OutputFormat.Json : CyCommandLine.OutputFormat.JsonSplit);
            }

            if (Compressed)
            {
                formats.Add(CyCommandLine.OutputFormat.Compressed);
            }

            return formats;
        }

        /// <summary>
        /// Full paths of the output folder and the log file, at least one format.
        /// </summary>
        public bool Validate()
        {
            OutputFolderError = IsFullPath(OutputFolder) ? null : "Enter the full path of a folder, for example D:\\cases\\host01.";
            FormatError = Sqlite || JsonIndex > 0 ? null : "Choose at least one format: the SQLite database or JSON.";
            LogFileError = !LogFileEnabled || IsFullPath(LogFile) ? null : "Enter the full path of a file, for example D:\\cases\\host01\\kraken.log.";

            return OutputFolderError == null && FormatError == null && LogFileError == null;
        }

        /// <summary>
        /// A new default output folder for the next collection, if the default is used.
        /// </summary>
        public void RenewDefaultOutputFolder()
        {
            if (!string.Equals(_outputFolder, _defaultOutputFolder, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _defaultOutputFolder = CreateDefaultOutputFolder();
            OutputFolder = _defaultOutputFolder;
        }

        // Next to the executable, e.g. on the USB stick kraken runs from
        private static string CreateDefaultOutputFolder()
        {
            var directory = Path.GetDirectoryName(Environment.ProcessPath) ?? Environment.CurrentDirectory;

            return Path.Combine(directory, $"kraken-{Environment.MachineName}-{DateTime.UtcNow:yyyyMMdd-HHmmss}Z");
        }

        private static bool IsFullPath(string path)
        {
            try
            {
                return !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path) && Path.GetFullPath(path).Length > 0;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void BrowseOutputFolder()
        {
            var dialog = new OpenFolderDialog { Title = "Output folder" };

            if (IsFullPath(OutputFolder) && Path.GetDirectoryName(OutputFolder) is { } parent && Directory.Exists(parent))
            {
                dialog.InitialDirectory = parent;
            }

            if (dialog.ShowDialog() == true)
            {
                OutputFolder = dialog.FolderName;
            }
        }

        private void BrowseLogFile()
        {
            // Entries are appended to an existing log file
            var dialog = new SaveFileDialog
            {
                Title = "Log file",
                FileName = LogFileName,
                Filter = "Log files (*.log)|*.log|All files (*.*)|*.*",
                OverwritePrompt = false
            };

            if (dialog.ShowDialog() == true)
            {
                LogFile = dialog.FileName;
            }
        }
    }
}
