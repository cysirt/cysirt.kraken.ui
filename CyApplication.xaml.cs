using System.Globalization;
using System.Windows;
using System.Windows.Threading;

using cysirt.foundation;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Application with the Fluent theme of Windows (light or dark, accent color).
    /// </summary>
    public partial class CyApplication : Application
    {
        /// <summary>E.g. "1.0.0".</summary>
        internal static string Version { get; } = typeof(CyApplication).Assembly.GetName().Version is { } version
            ? $"{version.Major}.{version.Minor}.{version.Build}"
            : string.Empty;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Like the console
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

            DispatcherUnhandledException += OnDispatcherUnhandledException;

            var logProvider = new CyLogProviderUi();
            CyLog.AddProvider(logProvider);

            MainWindow = new CyMainWindow(new CyMainViewModel(logProvider));
            MainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            CyLog.Shutdown();

            base.OnExit(e);
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            CyLog.Error($"Unexpected error (reason: \"{e.Exception.ToMessage()}\")");
            MessageBox.Show(MainWindow, $"An unexpected error occurred: {e.Exception.ToMessage()}", "CYSIRT Kraken", MessageBoxButton.OK, MessageBoxImage.Error);

            e.Handled = true;
        }
    }
}
