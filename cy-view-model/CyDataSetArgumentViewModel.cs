namespace cysirt.kraken.ui
{
    /// <summary>
    /// Switch of a data set argument, e.g. "include-message" of the event log.
    /// </summary>
    internal sealed class CyDataSetArgumentViewModel(string argument, string title, string description) : CyViewModel
    {
        private bool _isOn;

        /// <summary>Command line argument, e.g. "include-message".</summary>
        public string Argument { get; } = argument;

        public string Title { get; } = title;

        public string Description { get; } = description;

        public bool IsOn
        {
            get => _isOn;
            set => Set(ref _isOn, value);
        }
    }
}
