using Anchor.Core;
using Anchor.Core.Controls;
using Babelfisk.ViewModels.Input;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Babelfisk.WPF.Views.Input
{
    /// <summary>
    /// Interaction logic for StomachView.xaml
    /// </summary>
    public partial class StomachView : UserControl
    {
        private Key? _keyLastPressedKey;

        public StomachViewModel ViewModel
        {
            get { return this.DataContext as StomachViewModel; }
        }

        public StomachView()
        {
            InitializeComponent();

            dataGrid.Sorting += dataGrid_Sorting;
        }


        void KeyDownHandler(object sender, KeyEventArgs e)
        {
            var isNumber = e.Key.IsNumber(true);
            var isLetter = e.Key.IsLetterOrSpace();

            _keyLastPressedKey = e.Key;
            if (e.IsDown && (e.Key == Key.Return || isNumber || isLetter))
            {
                DataGridCell cell = null;
                //Enter datagrid editing mode when hitting enter on a cell
                if (!dataGrid.IsEditing())
                {
                    dataGrid.BeginEdit();
                    e.Handled = true; //Don't move focus to next row
                }
                else if (!dataGrid.IsCellEditing(ref cell) && cell != null)
                {
                    cell.IsEditing = true;
                    if (e.Key != Key.Return)
                        e.Handled = true;
                }
            }
            else if (e.IsDown && e.Key == Key.Escape)
            {
                if (dataGrid.IsEditing())
                {
                    dataGrid.CommitEdit(DataGridEditingUnit.Row, true);
                }
            }
        }


        private void dataGrid_RowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
        {
            //Make sure there are always to empty rows.
            System.Threading.Tasks.Task.Factory.StartNew(() =>
            {
                System.Threading.Thread.Sleep(100);
                new Action(() =>
                {
                    if (ViewModel != null)
                    {
                        ViewModel.SyncNewRows();
                    }
                }).Dispatch();
            });
        }


        #region Column value controls initialized


        private void TextBox_Initialized(object sender, EventArgs e)
        {
            dataGrid.TextBox_Initialized(sender, e, _keyLastPressedKey);
        }


        private void FilteredComboBox_Initialized(object sender, EventArgs e)
        {
            dataGrid.FilteredComboBox_Initialized(sender, e, _keyLastPressedKey);
        }


        #endregion


        private void PreviewKeyDown_Handler(object sender, KeyEventArgs e)
        {
            dataGrid.ArrowKeyNavigation(sender, e.Key);
        }


        #region Perform custom sorting


        void dataGrid_Sorting(object sender, DataGridSortingEventArgs e)
        {
            // switch off the datagrid's built-in sorting and handle via custom logic
            e.Handled = true;

            switch (e.Column.SortDirection)
            {
                case ListSortDirection.Ascending:
                    e.Column.SortDirection = ListSortDirection.Descending;
                    break;

                case ListSortDirection.Descending:
                default:
                    e.Column.SortDirection = ListSortDirection.Ascending;
                    break;
            }

            string column = e.Column.SortMemberPath;

            // delegate to the view model for actual sorting logic
            ViewModel.Sort(column, e.Column.SortDirection);
        }


        #endregion
    }
}
