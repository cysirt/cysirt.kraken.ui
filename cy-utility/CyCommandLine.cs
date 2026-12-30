using System.Diagnostics;
using System.Text;

using cysirt.foundation;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Console command line with the same settings as the UI.
    /// </summary>
    internal static class CyCommandLine
    {
        public const string Executable = @".\cysirt.kraken.console.exe";

        /// <summary>
        /// Arguments of the data set options.
        /// </summary>
        public static class Argument
        {
            public const string Days = "days";
            public const string IncludeMessage = "include-message";
            public const string NoFileObject = "no-file-object";
            public const string ResolveHosts = "resolve-hosts";
        }

        /// <summary>
        /// Values of "--output-format".
        /// </summary>
        public static class OutputFormat
        {
            public const string Json = "json";
            public const string JsonSplit = "json-split";
            public const string Sqlite = "sqlite";
            public const string Compressed = "compressed";
        }

        // Default of the console (release build)
        private const CyLog.LogLevel DefaultLogLevels =
            CyLog.LogLevel.Information | CyLog.LogLevel.Warning | CyLog.LogLevel.Error | CyLog.LogLevel.Notice | CyLog.LogLevel.Section;

        private static readonly (CyLog.LogLevel Level, string Name)[] LogLevelNames =
        [
            (CyLog.LogLevel.Information, "information"),
            (CyLog.LogLevel.Warning, "warning"),
            (CyLog.LogLevel.Error, "error"),
            (CyLog.LogLevel.Notice, "notice"),
            (CyLog.LogLevel.Section, "section"),
            (CyLog.LogLevel.Debug, "debug")
        ];

        /// <summary>
        /// Arguments of the collect command without the executable, defaults are left out.
        /// </summary>
        public static IReadOnlyList<string> Build(CyDataSetsViewModel dataSets, CyOutputViewModel output, CySettingsViewModel settings)
        {
            var arguments = new List<string> { "collect" };

            // "--all" with the data sets whose arguments differ from the defaults
            var all = dataSets.AllSelected;

            if (all)
            {
                arguments.Add("--all");
            }

            foreach (var dataSet in dataSets.DataSets.Where(dataSet => dataSet.IsSelected))
            {
                var dataSetArguments = dataSet.GetArguments().ToList();

                if (!all || dataSetArguments.Count > 0)
                {
                    arguments.Add(dataSet.Option);
                    arguments.AddRange(dataSetArguments);
                }
            }

            if (dataSets.ExportedFunctions || dataSets.ImportedFunctions)
            {
                arguments.Add("--data");

                if (dataSets.ExportedFunctions)
                {
                    arguments.Add("include-portable-executable-function-export");
                }

                if (dataSets.ImportedFunctions)
                {
                    arguments.Add("include-portable-executable-function-import");
                }
            }

            arguments.AddRange(["--output-directory", output.OutputFolder]);

            var formats = output.GetOutputFormats();

            if (formats is not [OutputFormat.Sqlite])
            {
                arguments.AddRange(["--output-format", .. formats]);
            }

            if (output.LogFileEnabled)
            {
                arguments.AddRange(["--log-file", output.LogFile]);
            }

            if (settings.LogLevels != DefaultLogLevels)
            {
                arguments.Add("--log-level");
                arguments.AddRange(LogLevelNames.Where(item => (settings.LogLevels & item.Level) != 0).Select(item => item.Name));
            }

            if (settings.ProcessPriority != ProcessPriorityClass.Normal)
            {
                arguments.AddRange(["--process-priority", settings.ProcessPriority == ProcessPriorityClass.Idle ? "idle" : "high"]);
            }

            return arguments;
        }

        /// <summary>
        /// Command line with the executable, quoted for cmd and PowerShell.
        /// </summary>
        public static string Format(IReadOnlyList<string> arguments) => string.Join(' ', [Executable, .. arguments.Select(Quote)]);

        // Rules of CommandLineToArgvW: backslashes are doubled before a quote
        private static string Quote(string argument)
        {
            if (argument.Length > 0 && !argument.Any(c => char.IsWhiteSpace(c) || c is '"' or ';' or '&' or '\''))
            {
                return argument;
            }

            var builder = new StringBuilder("\"");
            var backslashes = 0;

            foreach (var c in argument)
            {
                if (c == '\\')
                {
                    backslashes++;
                    continue;
                }

                builder.Append('\\', c == '"' ? backslashes * 2 + 1 : backslashes).Append(c);
                backslashes = 0;
            }

            return builder.Append('\\', backslashes * 2).Append('"').ToString();
        }
    }
}
