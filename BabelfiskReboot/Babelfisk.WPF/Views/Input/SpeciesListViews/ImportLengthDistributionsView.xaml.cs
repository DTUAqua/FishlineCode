using System;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Linq;
using System.Windows.Threading;
using Babelfisk.ViewModels.Input;

namespace Babelfisk.WPF.Views.Input
{
    public partial class ImportLengthDistributionsView : UserControl
    {
        private bool _messageScrollPending;

        public ImportLengthDistributionsView()
        {
            InitializeComponent();
            ((INotifyCollectionChanged)MessageList.Items).CollectionChanged += MessagesChanged;
        }

        /// <summary>
        /// Scrolls to the newest message after pending collection and layout updates have completed.
        /// </summary>
        private void MessagesChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action != NotifyCollectionChangedAction.Add || _messageScrollPending)
                return;

            _messageScrollPending = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                try
                {
                    if (MessageList.Items.Count > 0)
                        MessageList.ScrollIntoView(MessageList.Items[MessageList.Items.Count - 1]);
                }
                catch (Exception ex)
                {
                    Babelfisk.ViewModels.AViewModel.LogAndDispatchUnexpectedErrorMessageStatic(ex);
                }
                finally
                {
                    _messageScrollPending = false;
                }
            }));
        }

        // Binds the expanded table's weight column to its current preview row, including recycled rows.
        private void BindWeightColumnVisibility(object sender, RoutedEventArgs e)
        {
            try
            {
                var grid = (DataGrid)sender;
                var column = grid.Columns.First(x => x.SortMemberPath == "TotalWeight");
                BindingOperations.SetBinding(column, DataGridColumn.VisibilityProperty, new Binding("DataContext.HasWeightColumn")
                {
                    Source = grid,
                    Converter = new BooleanToVisibilityConverter(),
                    FallbackValue = Visibility.Collapsed
                });
            }
            catch (Exception ex)
            {
                Babelfisk.ViewModels.AViewModel.LogAndDispatchUnexpectedErrorMessageStatic(ex);
            }
        }

        /// <summary>
        /// Clears file selection while allowing each file's remove button to remain interactive.
        /// </summary>
        private void ClearFileSelection(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (ReferenceEquals(sender, e.OriginalSource) && e.AddedItems.Count > 0)
                    ((ListBox)sender).UnselectAll();
            }
            catch (Exception ex)
            {
                Babelfisk.ViewModels.AViewModel.LogAndDispatchUnexpectedErrorMessageStatic(ex);
            }
        }

        // Selects and scrolls to the first message belonging to the clicked preview row.
        private void ShowRowWarning(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = (Button)sender;
                var row = button.DataContext as ImportLengthDistributionsViewModel.PreviewRow;
                if (row == null || row.WarningMessage == null)
                    return;

                MessageList.SelectedItem = row.WarningMessage;
                MessageList.ScrollIntoView(row.WarningMessage);
                MessageList.Focus();
            }
            catch (Exception ex)
            {
                Babelfisk.ViewModels.AViewModel.LogAndDispatchUnexpectedErrorMessageStatic(ex);
            }
        }

        // Clears grid selection while keeping the controls inside each row interactive.
        private void ClearPreviewSelection(object sender, SelectedCellsChangedEventArgs e)
        {
            try
            {
                if (e.AddedCells.Count > 0)
                {
                    var grid = (DataGrid)sender;
                    grid.UnselectAll();
                    grid.UnselectAllCells();
                }
            }
            catch (Exception ex)
            {
                Babelfisk.ViewModels.AViewModel.LogAndDispatchUnexpectedErrorMessageStatic(ex);
            }
        }

        // Opens the file picker once the import window has loaded.
        private void OpenFilePickerOnLoad(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!(DataContext is ImportLengthDistributionsViewModel viewModel))
                    return;

                Loaded -= OpenFilePickerOnLoad;
                Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(async () =>
                {
                    try
                    {
                        if (IsLoaded)
                            await viewModel.AddFilesAsync(Window.GetWindow(this));
                    }
                    catch (Exception ex)
                    {
                        Babelfisk.ViewModels.AViewModel.LogAndDispatchUnexpectedErrorMessageStatic(ex);
                    }
                }));
            }
            catch (Exception ex)
            {
                Babelfisk.ViewModels.AViewModel.LogAndDispatchUnexpectedErrorMessageStatic(ex);
            }
        }
    }
}
