using System.Globalization;

using cysirt.kraken.core;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Data set with its switch and its arguments, e.g. the event log.
    /// </summary>
    internal sealed class CyDataSetViewModel(ICyCoreConfiguration.CollectOption dataSet, string option, string glyph, string title, string description) : CyViewModel
    {
        /// <summary>Like the command line.</summary>
        public const int MaximumDays = 36500;

        private bool _isSelected = true;
        private bool _isExpanded;
        private bool _fileObjects = true;
        private bool _limitDays;
        private string _days = "7";

        public ICyCoreConfiguration.CollectOption DataSet { get; } = dataSet;

        /// <summary>Command line option, e.g. "--event-log".</summary>
        public string Option { get; } = option;

        /// <summary>Symbol of the icon font.</summary>
        public string Glyph { get; } = glyph;

        public string Title { get; } = title;

        public string Description { get; } = description;

        /// <summary>E.g. "Administrator", null for none.</summary>
        public string? Badge { get; init; }

        /// <summary>Description of the file data switch, null if the data set references no files.</summary>
        public string? FileObjectsDescription { get; init; }

        /// <summary>Description of the time period, null if the data set has none.</summary>
        public string? PeriodDescription { get; init; }

        public IReadOnlyList<CyDataSetArgumentViewModel> Arguments { get; init; } = [];

        public bool HasFileObjects => FileObjectsDescription != null;

        public bool HasPeriod => PeriodDescription != null;

        public bool HasOptions => HasFileObjects || HasPeriod || Arguments.Count > 0;

        public bool IsSelected
        {
            get => _isSelected;
            set => Set(ref _isSelected, value);
        }

        public bool IsExpanded
        {
            get => _isExpanded;
            set => Set(ref _isExpanded, value);
        }

        /// <summary>False for "no-file-object".</summary>
        public bool FileObjects
        {
            get => _fileObjects;
            set => Set(ref _fileObjects, value);
        }

        /// <summary>Selected time period: 0 all, 1 the last days.</summary>
        public int PeriodIndex
        {
            get => _limitDays ? 1 : 0;
            set
            {
                if (Set(ref _limitDays, value == 1, nameof(LimitDays)))
                {
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(DaysError));
                }
            }
        }

        public bool LimitDays => _limitDays;

        public string Days
        {
            get => _days;
            set
            {
                if (Set(ref _days, value))
                {
                    OnPropertyChanged(nameof(DaysError));
                }
            }
        }

        /// <summary>Null for all or if invalid.</summary>
        public int? DaysValue =>
            _limitDays && int.TryParse(_days.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var days) && days is >= 1 and <= MaximumDays
                ? days
                : null;

        public string? DaysError => _limitDays && DaysValue == null ? $"Enter a whole number of days from 1 to {MaximumDays}." : null;

        /// <summary>
        /// Command line arguments that differ from the defaults, e.g. "include-message", "no-file-object", "days=7".
        /// </summary>
        public IEnumerable<string> GetArguments()
        {
            foreach (var argument in Arguments.Where(argument => argument.IsOn))
            {
                yield return argument.Argument;
            }

            if (HasFileObjects && !FileObjects)
            {
                yield return CyCommandLine.Argument.NoFileObject;
            }

            if (DaysValue is { } days)
            {
                yield return $"{CyCommandLine.Argument.Days}={days.ToString(CultureInfo.InvariantCulture)}";
            }
        }

        public bool IsOn(string argument) => Arguments.Any(item => item.IsOn && item.Argument == argument);
    }
}
