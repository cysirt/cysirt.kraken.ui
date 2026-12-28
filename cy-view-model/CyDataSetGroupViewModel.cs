namespace cysirt.kraken.ui
{
    /// <summary>
    /// Data sets of a group, e.g. "System".
    /// </summary>
    internal sealed class CyDataSetGroupViewModel(string title, IReadOnlyList<CyDataSetViewModel> dataSets)
    {
        public string Title { get; } = title;

        public IReadOnlyList<CyDataSetViewModel> DataSets { get; } = dataSets;
    }
}
