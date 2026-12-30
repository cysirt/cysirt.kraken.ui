using System.ComponentModel;
using System.Windows;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Main window, closes during a collection only after it was cancelled.
    /// </summary>
    internal partial class CyMainWindow : Window
    {
        private readonly CyMainViewModel _viewModel;
        private bool _closeAfterCollection;

        public CyMainWindow(CyMainViewModel viewModel)
        {
            InitializeComponent();

            DataContext = _viewModel = viewModel;

            viewModel.Collection.Finished += (_, _) =>
            {
                if (_closeAfterCollection)
                {
                    Close();
                }
            };
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (_viewModel.IsRunning)
            {
                e.Cancel = true;

                if (!_closeAfterCollection &&
                    MessageBox.Show(this, "A collection is running. Cancel it, remove the collected data and close CYSIRT Kraken?", "CYSIRT Kraken",
                        MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    _closeAfterCollection = true;
                    _viewModel.Collection.Cancel();
                }
            }

            base.OnClosing(e);
        }
    }
}
