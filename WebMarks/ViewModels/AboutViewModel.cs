using System;
using System.Reactive;

using Avalonia.Platform;

using ReactiveUI;

namespace WebMarks.ViewModels;

public class AboutViewModel : ViewModelBase
{
    public ReactiveCommand<Unit, Unit> LinkClickedCommand { get; }


    //Propriété Binding
    public string NomCourt { get; } = AppInfo.APP_SHORT_NAME;
    public string NomLong { get; } = AppInfo.APP_NAME;
    public string Desciption { get; } = AppInfo.APP_DESCRIPTION;

    public string Version { get; } = "";
    public string Developper { get; } = AppInfo.DEVELOPPER;
    public string DateDebut { get; } = AppInfo.START_DATE;
    public string CopyRigth { get; } = "";

    public string Repository { get; } = AppInfo.REPO_URI;

    public string History { get; private set; }



    public AboutViewModel(Action closeAction)
    {
        // On crée la commande qui exécute l'action passée par le parent
        CloseCommand = ReactiveCommand.Create(closeAction);

        AppInfo info = new();
        Version = info.Version.ToString();
        CopyRigth = info.COPYRIGTH;
        History = GetHistory();

        LinkClickedCommand = ReactiveCommand.Create(LinkClicked);
    }

    // Commande pour fermer le dialogue
    public ReactiveCommand<Unit, Unit> CloseCommand { get; }



    private static string GetHistory()
    {
        Uri uri = new(@"avares://WebMarks/Assets/Historique.txt");

        if (!AssetLoader.Exists(uri))
            return "/!\\ Historique non trouvé à l'adresse : " + uri.ToString();

        using var resource = AssetLoader.Open(uri);
        using var reader = new System.IO.StreamReader(resource);

        return reader.ReadToEnd();
    }


    private void LinkClicked()
        => Core.UrlHelpers.UrlOpener.Open(AppInfo.REPO_URI);

}
