using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using WebMarks.Models;
using WebMarks.ViewModels;

namespace WebMarks.Views;

public partial class LinkShow : UserControl
{
    public LinkShow()
    {
        InitializeComponent();
        DataContext = new LinkShowViewModel();

        MyDataGrid.SelectionChanged += (s, e) => // Synchronisation manuelle de la selection multiple
        {
            var vm = (LinkShowViewModel)DataContext;
            if (vm?.Store != null)
            {
                vm.Store.Selections.SelectedMarks.Clear();
                foreach (var item in MyDataGrid.SelectedItems)
                    vm.Store.Selections.SelectedMarks.Add((Mark)item);
            }
        };
    }

}