using System.IO;

using cysirt.kraken.core;

using static cysirt.kraken.core.ICyCoreConfiguration;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Core configuration of the UI settings, the same as of the console with <see cref="CyCommandLine.Build"/>.
    /// </summary>
    internal static class CyCollectConfiguration
    {
        public static ICyCoreConfiguration Build(CyDataSetsViewModel dataSets, CyOutputViewModel output, CySettingsViewModel settings)
        {
            var configuration = CyCoreConfiguration.Create();

            // Arguments only of the selected data sets, like the given options of the console
            foreach (var dataSet in dataSets.DataSets.Where(dataSet => dataSet.IsSelected))
            {
                configuration.CollectOptions |= dataSet.DataSet;

                if (dataSet.HasFileObjects && !dataSet.FileObjects)
                {
                    configuration.NoFileObjects |= dataSet.DataSet;
                }

                switch (dataSet.DataSet)
                {
                    case CollectOption.BrowserHistory:
                        configuration.BrowserHistoryDays = dataSet.DaysValue;
                        break;

                    case CollectOption.EventLog:
                        configuration.EventLogDays = dataSet.DaysValue;

                        if (dataSet.IsOn(CyCommandLine.Argument.IncludeMessage))
                        {
                            configuration.EventLogArguments |= EventLogArgument.IncludeMessage;
                        }

                        break;

                    case CollectOption.Prefetch:
                        configuration.PrefetchDays = dataSet.DaysValue;
                        break;

                    case CollectOption.UsnJournal:
                        configuration.UsnJournalDays = dataSet.DaysValue;
                        break;

                    case CollectOption.TcpConnection when dataSet.IsOn(CyCommandLine.Argument.ResolveHosts):
                        configuration.TcpConnectionArguments |= ConnectionArgument.ResolveHostNames;
                        break;

                    case CollectOption.UdpConnection when dataSet.IsOn(CyCommandLine.Argument.ResolveHosts):
                        configuration.UdpConnectionArguments |= ConnectionArgument.ResolveHostNames;
                        break;
                }
            }

            if (dataSets.ExportedFunctions)
            {
                configuration.DataOptions |= DataOption.PortableExecutableFunctionExport;
            }

            if (dataSets.ImportedFunctions)
            {
                configuration.DataOptions |= DataOption.PortableExecutableFunctionImport;
            }

            configuration.OutputDirectory = Path.GetFullPath(output.OutputFolder);

            foreach (var format in output.GetOutputFormats())
            {
                configuration.OutputOptions |= format switch
                {
                    CyCommandLine.OutputFormat.Json => OutputOption.Json,
                    CyCommandLine.OutputFormat.JsonSplit => OutputOption.JsonSplit,
                    CyCommandLine.OutputFormat.Sqlite => OutputOption.Sqlite,
                    _ => OutputOption.Compressed
                };
            }

            configuration.ProcessPriority = settings.ProcessPriority;

            return configuration;
        }
    }
}
