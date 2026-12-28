namespace cysirt.kraken.ui
{
    internal enum CyCollectionState
    {
        /// <summary>No collection yet.</summary>
        Ready,

        Running,

        /// <summary>Stops after the current step.</summary>
        Cancelling,

        Finished
    }
}
