using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Reactive;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading.Tasks;

using ReactiveUI;
using ReactiveUI.Avalonia;

using WebMarks.Core;
using WebMarks.Core.Utils;
using WebMarks.Services.Dialog;
using WebMarks.Services.MarksManagers;
using WebMarks.Services.Validator;

namespace WebMarks.ViewModels;


/// <summary>
/// ViewModel principal de l'application, gérant la logique de la fenêtre de démarrage,
/// la détection des navigateurs et les commandes globales.
/// </summary>
public class MainWindowViewModel : DatasViewModelBase
{
    //EVO : passerr par un progress reporter qui calcule aussi le temps restant.


    /// <summary> Commande pour ouvrir un navigateur spécifique ou un profil. </summary>
    internal ReactiveCommand<MenuItemViewModel, Unit> OpenCommand { get; private set; }
    /// <summary> Commande pour quitter l'application. </summary>
    internal ReactiveCommand<Unit, Unit> ExitAppCommand { get; private set; }
    internal ReactiveCommand<Unit, Unit> CheckCommand { get; private set; }
    internal ReactiveCommand<Unit, Unit> PauseCommand { get; private set; }
    internal ReactiveCommand<Unit, Unit> ResumeCommand { get; private set; }
    internal ReactiveCommand<Unit, Unit> CancelCommand { get; private set; }
    internal ReactiveCommand<Unit, Unit> AboutCommand { get; private set; }


    private ViewModelBase? _content = null;
    private BrowserDetector? _browsersDetector;
    //Progress
    private UrlValidator Validator => Store.Validator;
    private int _progressValue = 0;
    private int _maxValue = 1;


    public ViewModelBase? Content
    {
        get => _content;
        set => this.RaiseAndSetIfChanged(ref _content, value);
    }
    /// <summary> Liste des navigateurs détectés formatés pour l'affichage dans le menu. </summary>
    internal ObservableCollection<MenuItemViewModel> InstalledBrowsersMenu { get; } = [];
    public int ProgressValue
    {
        get => _progressValue;
        set => this.RaiseAndSetIfChanged(ref _progressValue, value);
    }
    public int MaxValue
    {
        get => _maxValue;
        set => this.RaiseAndSetIfChanged(ref _maxValue, value);
    }


    /// <summary>
    /// Initialise une nouvelle instance de <see cref="MainWindowViewModel"/>.
    /// Configure les services, les commandes et le menu des navigateurs.
    /// </summary>
    public MainWindowViewModel()
    {
        Dialog = new DialogService();

        InitializeCommands();
        InitializeMenu();

        Validator.Progress.ObserveOn(AvaloniaScheduler.Instance)
                          .Subscribe(info =>
                          {
                              ProgressValue = info.Current;
                              MaxValue = info.Total;
                          })
                          .DisposeWith(Disposables);
    }

    /// <summary>
    /// Initialise les instances des commandes réactives de la fenêtre.
    /// </summary>
    [MemberNotNull(nameof(OpenCommand), nameof(ExitAppCommand),
                   nameof(CheckCommand), nameof(PauseCommand), nameof(ResumeCommand), nameof(CancelCommand),
                   nameof(AboutCommand))]
    private void InitializeCommands()
    {
        //Menu
        OpenCommand = ReactiveCommand.Create<MenuItemViewModel>(OpenFile);
        ExitAppCommand = ReactiveCommand.Create(CloseApp);

        //Progress
        CheckCommand = ReactiveCommand.Create(
               () =>
               {
                   List<UrlBase> temp = [];
                   temp.AddRange(Store.Selections.SelectedMarks);
                   temp.AddRange(Store.Selections.SelectedMarks);

                   Validator.CheckUrls(temp);
               },
               Store.WhenAnyValue(
                    x => x.Selections.SelectedDomains.Count,
                    x => x.Selections.SelectedMarks.Count,
                    (domCount, marCount) => domCount > 0 || marCount > 0
                ));
        PauseCommand = ReactiveCommand.Create(Validator.Pause, Validator.WhenAnyValue(x => x.IsRunning));
        ResumeCommand = ReactiveCommand.Create(Validator.Resume, Validator.WhenAnyValue(x => x.IsPaused));
        CancelCommand = ReactiveCommand.Create(
            Validator.Cancel, // 1. L'action
            Validator.WhenAnyValue( // 2. La condition (Observable)
                x => x.IsRunning,
                x => x.IsPaused,
                (running, paused) => running || paused // On combine ici
        ));

        AboutCommand = ReactiveCommand.Create(() => { Content = new AboutViewModel(() => Content = null); });
    }

    /// <summary>
    /// Scanne le système pour identifier les navigateurs installés et remplit <see cref="InstalledBrowsersMenu"/>.
    /// </summary>
    private void InitializeMenu()
    {
        _browsersDetector = new();
        WebBrowserEnum[] installed = _browsersDetector.GetInstalledBrowser();
        MenuItemViewModel mainBrowser;

        for (int i = 0; i < installed.Length; i++)
        {
            mainBrowser = new MenuItemViewModel()
            {
                Header = installed[i].ToString(),
                Command = OpenCommand,
                Browser = installed[i],
                ParametreName = ""
            };

            InstalledBrowsersMenu.Add(mainBrowser);
            AddSubMenu(mainBrowser);
        }

        _browsersDetector = null;
    }

    /// <summary>
    /// Ajoute les sous-menus correspondants aux profils utilisateurs d'un navigateur donné.
    /// </summary>
    /// <param name="menuItem">L'élément de menu du navigateur parent.</param>
    private void AddSubMenu(MenuItemViewModel menuItem)
    {
        string[] profils = _browsersDetector!.GetProfils(menuItem.Browser);

        if (profils.Length == 0)
            return;

        for (int j = 0; j < profils.Length; j++)
        {
            menuItem.SubItems.Add(
                new MenuItemViewModel()
                {
                    Header = profils[j],
                    Command = OpenCommand,
                    Browser = menuItem.Browser,
                    ParametreName = profils[j]
                }
            );
        }
    }


    #region Menu commands

    /// <summary>
    /// Tente de charger le gestionnaire de marque-pages pour le navigateur sélectionné.
    /// </summary>
    /// <param name="menu">Le modèle de menu contenant les informations du navigateur.</param>
    private void OpenFile(MenuItemViewModel menu) //FIXME : à placer dans le DatasStore avec un fromFile.
    {
        bool builded = ManagerBuilder.TryBuildManager(menu.Browser, menu.ParametreName, out MarksManager? manager, out Exception? exception);

        if (!builded)
        {
            Dbug.FromException(exception ?? new("Manager not builded"));
            Store.MarkManager = ManagerBuilder.CreateEmpty();
            return;
        }

        Store.MarkManager = manager;
    }

    /// <summary>
    /// Ferme proprement l'application en vérifiant le cycle de vie du bureau Avalonia.
    /// </summary>
    private void CloseApp()
    {
        if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
            desktop.Shutdown();
    }

    /// <summary> Gère les opérations de nettoyage lors de la fermeture de la fenêtre. </summary>
    internal Task WindowClosing()
    {
        //FIXME : à implémenter
        return Task.CompletedTask;
    }

    /// <summary> Ouvre un fichier de données local. </summary>
    internal Task OpenFile(string localPath)
    {
        //FIXME : à implémenter
        return Task.CompletedTask;
    }

    /// <summary>
    /// Tente de charger des données à partir d'un fichier SQLite spécifique.
    /// </summary>
    /// <param name="localPath">Chemin complet vers le fichier SQLite.</param>
    internal async Task OpenSqliteFile(string localPath)
    {
        if (!ManagerBuilder.TryBuildManagerFromSqlite(localPath, out MarksManager? manager, out Exception? exception))
        {
            Store.MarkManager = ManagerBuilder.CreateEmpty();
            return;
        }

        Store.MarkManager = manager;
    }

    #endregion

}

