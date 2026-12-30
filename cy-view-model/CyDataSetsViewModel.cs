using System.ComponentModel;
using System.Windows.Input;

using cysirt.kraken.core;

using static cysirt.kraken.core.ICyCoreConfiguration;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Data sets page: the data sets in groups (order of volatility, like the collection) and the data of all data sets.
    /// </summary>
    internal sealed class CyDataSetsViewModel : CyViewModel
    {
        private const string Administrator = "Administrator";
        private const string FileData = "Hashes and signatures of ";

        private bool _exportedFunctions;
        private bool _importedFunctions;
        private string? _error;

        public CyDataSetsViewModel()
        {
            Groups =
            [
                new("Network and processes",
                [
                    new(CollectOption.TcpConnection, "--tcp-connection", "", "TCP connections", "Connections with their processes")
                    {
                        Arguments = [ResolveHosts()]
                    },
                    new(CollectOption.UdpConnection, "--udp-connection", "", "UDP endpoints", "Endpoints with their processes")
                    {
                        Arguments = [ResolveHosts()]
                    },
                    new(CollectOption.Process, "--process", "", "Processes", "Running processes, their command lines and modules")
                    {
                        FileObjectsDescription = FileData + "the executables and modules"
                    },
                    new(CollectOption.DnsCache, "--dns-cache", "", "DNS cache", "Recently resolved host names")
                    {
                        Badge = Administrator
                    },
                    new(CollectOption.NetworkConfiguration, "--network-configuration", "", "Network configuration", "Adapters, routes, neighbors, hosts file, proxies, shares"),
                    new(CollectOption.LogonSession, "--logon-session", "", "Logon sessions", "Who is logged on, since when and how")
                ]),
                new("System",
                [
                    new(CollectOption.Service, "--service", "", "Services", "Windows services and their executables")
                    {
                        FileObjectsDescription = FileData + "the executables and service DLLs"
                    },
                    new(CollectOption.Driver, "--driver", "", "Drivers", "Kernel drivers and their files")
                    {
                        FileObjectsDescription = FileData + "the driver files"
                    },
                    new(CollectOption.UserAccount, "--user-account", "", "User accounts", "Local accounts and their groups"),
                    new(CollectOption.SecurityConfiguration, "--security-configuration", "", "Security configuration", "Microsoft Defender with its exclusions, firewall rules"),
                    new(CollectOption.UsbDevice, "--usb-device", "", "USB devices", "Devices with their first and last connection"),
                    new(CollectOption.AutoStart, "--auto-start", "", "Auto-start entries", "Run keys, startup folders, scheduled tasks, browser extensions")
                    {
                        FileObjectsDescription = FileData + "the started programs"
                    }
                ]),
                new("Execution traces",
                [
                    new(CollectOption.ApplicationCompatibilityCache, "--application-compatibility-cache", "", "Application Compatibility Cache", "ShimCache entries of programs")
                    {
                        FileObjectsDescription = FileData + "the listed files"
                    },
                    new(CollectOption.AmCache, "--am-cache", "", "AmCache", "Installed and executed programs")
                    {
                        Badge = Administrator,
                        FileObjectsDescription = FileData + "the listed files"
                    },
                    new(CollectOption.Prefetch, "--prefetch", "", "Prefetch", "Program runs and the files they loaded")
                    {
                        Badge = Administrator,
                        FileObjectsDescription = FileData + "the programs and the files they loaded (often hundreds per program)",
                        PeriodDescription = "Prefetch files with a run in the period"
                    }
                ]),
                new("Activity",
                [
                    new(CollectOption.UserActivity, "--user-activity", "", "User activity", "Started programs, recent files, PowerShell history")
                    {
                        FileObjectsDescription = FileData + "the programs and opened files"
                    },
                    new(CollectOption.BrowserHistory, "--browser-history", "", "Browser history", "Visits and downloads of Chromium-based browsers and Firefox")
                    {
                        FileObjectsDescription = FileData + "the downloaded files",
                        PeriodDescription = "History of the period"
                    },
                    new(CollectOption.EventLog, "--event-log", "", "Event log", "Forensically relevant events")
                    {
                        Arguments =
                        [
                            new(CyCommandLine.Argument.IncludeMessage, "Message text", "Rendered in the language of the system")
                        ],
                        FileObjectsDescription = FileData + "the files in the events",
                        PeriodDescription = "Events of the period"
                    },
                    new(CollectOption.UsnJournal, "--usn-journal", "", "USN journal", "File listing and file changes of the volumes")
                    {
                        Badge = Administrator,
                        FileObjectsDescription = FileData + "the changed files that still exist",
                        PeriodDescription = "Changes of the period, the file listing stays complete"
                    }
                ])
            ];

            DataSets = [.. Groups.SelectMany(group => group.DataSets)];

            foreach (var dataSet in DataSets)
            {
                dataSet.PropertyChanged += OnDataSetChanged;
            }

            SelectAllCommand = new CyRelayCommand(() =>
            {
                var select = !AllSelected;

                foreach (var dataSet in DataSets)
                {
                    dataSet.IsSelected = select;
                }
            });
        }

        public IReadOnlyList<CyDataSetGroupViewModel> Groups { get; }

        public IReadOnlyList<CyDataSetViewModel> DataSets { get; }

        public bool AllSelected => DataSets.All(dataSet => dataSet.IsSelected);

        public string SelectionText => $"{DataSets.Count(dataSet => dataSet.IsSelected)} of {DataSets.Count} selected";

        public string SelectAllText => AllSelected ? "Clear selection" : "Select all";

        public ICommand SelectAllCommand { get; }

        /// <summary>"--data include-portable-executable-function-export".</summary>
        public bool ExportedFunctions
        {
            get => _exportedFunctions;
            set => Set(ref _exportedFunctions, value);
        }

        /// <summary>"--data include-portable-executable-function-import".</summary>
        public bool ImportedFunctions
        {
            get => _importedFunctions;
            set => Set(ref _importedFunctions, value);
        }

        public string? Error
        {
            get => _error;
            private set => Set(ref _error, value);
        }

        /// <summary>
        /// At least one data set selected and valid arguments; expands the data sets with errors.
        /// </summary>
        public bool Validate()
        {
            Error = DataSets.Any(dataSet => dataSet.IsSelected) ? null : "Select at least one data set.";

            var invalid = DataSets.Where(dataSet => dataSet.IsSelected && dataSet.DaysError != null).ToList();

            foreach (var dataSet in invalid)
            {
                dataSet.IsExpanded = true;
            }

            return Error == null && invalid.Count == 0;
        }

        private static CyDataSetArgumentViewModel ResolveHosts() =>
            new(CyCommandLine.Argument.ResolveHosts, "Resolve host names", "Reverse DNS lookups of the addresses, causes network traffic the owner of the DNS server may notice");

        private void OnDataSetChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(CyDataSetViewModel.IsSelected))
            {
                return;
            }

            if (DataSets.Any(dataSet => dataSet.IsSelected))
            {
                Error = null;
            }

            OnPropertyChanged(nameof(AllSelected));
            OnPropertyChanged(nameof(SelectionText));
            OnPropertyChanged(nameof(SelectAllText));
        }
    }
}
