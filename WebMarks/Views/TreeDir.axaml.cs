using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using WebMarks.ViewModels;

namespace WebMarks.Views;

public partial class TreeDir : UserControl
{
    public TreeDir()
    {
        InitializeComponent();
        DataContext = new TreeDirViewModel();
    }
}