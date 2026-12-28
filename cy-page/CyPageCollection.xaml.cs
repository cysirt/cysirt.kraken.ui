using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Collection page, see <see cref="CyCollectionViewModel"/>. The log shows the last entry unless the user selected entries.
    /// </summary>
    public partial class CyPageCollection : UserControl
    {
        private INotifyCollectionChanged? _logView;
        private bool _scrollPending;

        public CyPageCollection()
        {
            InitializeComponent();

            // The page is created again for each visit, the view model keeps the entries
            Loaded += (_, _) =>
            {
                _logView = (DataContext as CyCollectionViewModel)?.LogView;

                if (_logView != null)
                {
                    _logView.CollectionChanged += OnLogChanged;
                }

                ScrollToEnd();
            };

            Unloaded += (_, _) =>
            {
                if (_logView != null)
                {
                    _logView.CollectionChanged -= OnLogChanged;
                    _logView = null;
                }
            };
        }

        private void OnLogChanged(object? sender, NotifyCollectionChangedEventArgs e) => ScrollToEnd();

        private void OnLogSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Log.SelectedItems.Count == 0)
            {
                ScrollToEnd();
            }
        }

        // Escape clears the selection, the log follows again
        private void OnLogKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && Log.SelectedItems.Count > 0)
            {
                Log.UnselectAll();
                e.Handled = true;
            }
        }

        // After the layout of new entries, once for several entries
        private void ScrollToEnd()
        {
            if (_scrollPending)
            {
                return;
            }

            _scrollPending = true;

            Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                _scrollPending = false;

                if (Log.SelectedItems.Count == 0 && Log.Items.Count > 0)
                {
                    Log.ScrollIntoView(Log.Items[^1]);
                }
            });
        }

        // Selected entries as in the log file, one per line
        private void OnCopyLog(object sender, ExecutedRoutedEventArgs e)
        {
            var selected = Log.SelectedItems.Cast<CyLogEntry>().ToHashSet();

            var lines = Log.Items.Cast<CyLogEntry>()
                .Where(selected.Contains)
                .Select(entry => entry.Scope != null ? $"{entry.Time} [{entry.Level}] {entry.Scope} {entry.Message}" : $"{entry.Time} [{entry.Level}] {entry.Message}");

            try
            {
                Clipboard.SetText(string.Join(Environment.NewLine, lines));
            }
            catch (Exception)
            {
                // The clipboard can be locked by another application
            }
        }
    }
}
