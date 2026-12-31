# cysirt.kraken.ui

Windows forensic data collector with a user interface. The UI edition of CYSIRT Kraken configures and runs live response and triage collections for digital forensics and incident response (DFIR) in a window, without installation and without the command line.

## Download

Get the executable from the [latest release](https://github.com/cysirt/cysirt.kraken.release/releases/latest).

## Features

- **19 data sets:** TCP connections, UDP endpoints, processes, DNS cache, network configuration, logon sessions, services, drivers, user accounts, security configuration, USB devices, auto-start entries, Application Compatibility Cache (ShimCache), AmCache, Prefetch, user activity, browser history, Windows Event Log (including Sysmon) and NTFS USN journal
- **Settings per data set:** time period, file data (hashes, entropy, version information, PE header data, Authenticode signature) and further arguments
- **Live progress:** current data set and log with filters for warnings and errors; cancelling stops within seconds and removes the collected data
- **Output:** SQLite database, one JSON file or one JSON file per data set, optionally compressed
- **Administrator rights:** data sets that need them are marked, and CYSIRT Kraken offers to restart as administrator
- **Repeatable:** copies the matching console command to run the same collection on other systems

## Requirements

64-bit Windows 10, Windows 11, Windows Server 2016 and later (x64 executable) or 32-bit Windows 10 (x86 executable). On servers without a desktop (Server Core), use the console edition. The executable is self-contained, so no .NET installation is needed, and it runs from a USB stick or a network share. It unpacks its display libraries (about 8 MB) into the temp folder of the user; for the smallest footprint on the system, use the console edition.

## Related projects

- [cysirt.kraken.release](https://github.com/cysirt/cysirt.kraken.release): downloads
- [cysirt.kraken.console](https://github.com/cysirt/cysirt.kraken.console): console edition
- [cysirt.kraken.core](https://github.com/cysirt/cysirt.kraken.core): collection engine
- [cysirt.foundation](https://github.com/cysirt/cysirt.foundation): base library

## License

MIT License, see [LICENSE](LICENSE).
