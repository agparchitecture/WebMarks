using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using WebMarks.Services.Dialog;
using WebMarks.ViewModels;

namespace WebMarks.Views;

public partial class MainWindow : Window
{

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();

        InitiMenu();
    }

    ~MainWindow()
    {
        MnuSqlite.Click -= MnuOpenFile;
        MnuHtml.Click -= MnuOpenFile;
    }

    private void InitiMenu()
    {
        MnuSqlite.Click += MnuOpenFile;
        MnuHtml.Click += MnuOpenFile;
        KeyUp += MainWindow_KeyUp;
    }

    private void MnuOpenFile(object? sender, RoutedEventArgs e)
    {
        _ = MnuOpenFileAsync(sender, e);
    }

    private async Task MnuOpenFileAsync(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
            throw new Exception("The datacontext is not MainViewModel");

        var ret = await DialogService.Quick.OpenFileAsync(new()
        {
            Title = "Ouvrir fichier ...",
            Patterns = ["*.sqlite;*.db|Base de données firefox", ]
        });

        if (ret is null) return;

        string? localPath = ret[0].TryGetLocalPath(); //CHECK: prévoir si racine ou pas et log error ...

        if (!string.IsNullOrEmpty(localPath))
            await vm.OpenSqliteFile(localPath);
    }

    private async void MainWindow_KeyUp(object? sender, Avalonia.Input.KeyEventArgs e)
    {
        if (e.KeyModifiers == Avalonia.Input.KeyModifiers.Control &&
            e.Key == Avalonia.Input.Key.F4)
            await HandleCloseAsync();
    }

    private async Task HandleCloseAsync()
    {
        if (DataContext is not MainWindowViewModel vm)
            throw new Exception("La view model de la fenêtre n'est pas conforme");

        IsEnabled = false;
        await vm.WindowClosing();

        _isClosing = true;
        Close();
    }

    private bool _isClosing = false;

    private async void OnWindowClosingAsync(object? sender, CancelEventArgs e)
    {
        if (_isClosing)
            return;

        e.Cancel = true;
        await HandleCloseAsync();
    }

}