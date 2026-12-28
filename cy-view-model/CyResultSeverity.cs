namespace cysirt.kraken.ui
{
    /// <summary>
    /// Severity of the result of a collection, the color of its banner.
    /// </summary>
    internal enum CyResultSeverity
    {
        Success,

        /// <summary>Finished, but steps failed.</summary>
        Warning,

        /// <summary>Not completed.</summary>
        Error,

        Cancelled
    }
}
