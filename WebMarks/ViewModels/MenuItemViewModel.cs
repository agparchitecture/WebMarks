using System.Collections.ObjectModel;
using System.Windows.Input;
using ReactiveUI;

using WebMarks.Core.Utils;

namespace WebMarks.ViewModels;


internal class MenuItemViewModel : ReactiveObject
{
    public string Header { get; init; } = "";
    public ICommand? Command { get; init; } = null;
    public WebBrowserEnum Browser { get; init; } = WebBrowserEnum.Undefined;
    public string ParametreName { get; init; } = "";

    // Enfants gérés dynamiquement
    public ObservableCollection<MenuItemViewModel> SubItems { get; } = [];

    public MenuItemViewModel() { }

    public MenuItemViewModel(string header, ICommand? command = null)
    {
        Header = header;
        Command = command;
    }

}
