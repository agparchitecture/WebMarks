using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using WebMarks.ViewModels;

namespace WebMarks.Views;

public partial class DomaineShow : UserControl
{
    public DomaineShow()
    {
        InitializeComponent();
        DataContext = new DomaineShowViewModel();
    }
}