using System.ComponentModel;
using System.Diagnostics;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Restart with administrator rights.
    /// </summary>
    internal static class CyElevation
    {
        // ERROR_CANCELLED
        private const int Cancelled = 1223;

        /// <returns>True if the elevated instance started, false if the user cancelled the prompt.</returns>
        /// <exception cref="Win32Exception">The instance cannot be started.</exception>
        public static bool RestartAsAdministrator()
        {
            var fileName = Environment.ProcessPath ?? throw new InvalidOperationException("The path of the executable is unknown");

            try
            {
                Process.Start(new ProcessStartInfo(fileName) { UseShellExecute = true, Verb = "runas" })?.Dispose();
                return true;
            }
            catch (Win32Exception e) when (e.NativeErrorCode == Cancelled)
            {
                return false;
            }
        }
    }
}
