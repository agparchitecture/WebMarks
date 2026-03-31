using System;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using ReactiveUI;
using WebMarks.Services.Dialog.Models;

namespace WebMarks.Services.Dialog;

/// <summary>
/// ViewModel gérant la logique d'affichage et d'interaction d'une boîte de dialogue personnalisée (Overlay).
/// </summary>
public class MboxViewModel : ReactiveObject
{
    private CompositeDisposable _disposables = [];
    private DialogResult _bt1Result = DialogResult.None;
    private DialogResult _bt2Result = DialogResult.None;
    private DialogResult _bt3Result = DialogResult.None;
    private bool _isActive;

    /// <summary>
    /// Événement déclenché pour demander la fermeture de la vue avec le résultat choisi.
    /// </summary>
    public event Action<DialogResult>? RequestClose;


    /// <summary>Commande associée au premier bouton.</summary>
    public ReactiveCommand<Unit, Unit> Bt1Command { get; }
    /// <summary>Commande associée au deuxième bouton.</summary>
    public ReactiveCommand<Unit, Unit> Bt2Command { get; }
    /// <summary>Commande associée au troisième bouton.</summary>
    public ReactiveCommand<Unit, Unit> Bt3Command { get; }


    /// <summary>Obtient le message principal à afficher.</summary>
    public string Title { get; } = "";
    /// <summary>Obtient le message principal à afficher.</summary>
    public string Message { get; } = "Message non défini";

    /// <summary>Texte du bouton 1 (ex: "OK", "Oui").</summary>
    public string? Button1Text { get; private set; }
    /// <summary>Indique si le bouton 1 doit être affiché.</summary>
    public bool IsButton1Visible => !string.IsNullOrEmpty(Button1Text);

    /// <summary>Texte du bouton 2 (ex: "Annuler", "Non").</summary>
    public string? Button2Text { get; private set; }
    /// <summary>Indique si le bouton 2 doit être affiché.</summary>
    public bool IsButton2Visible => !string.IsNullOrEmpty(Button2Text);

    /// <summary>Texte du bouton 3 (ex: "Ignorer").</summary>
    public string? Button3Text { get; private set; }
    /// <summary>Indique si le bouton 3 doit être affiché.</summary>
    public bool IsButton3Visible => !string.IsNullOrEmpty(Button3Text);

    /// <summary>Données SVG de l'icône à afficher.</summary>
    public string IconData { get; private set; } = "";
    /// <summary>Couleur (Hex ou nom) de l'icône.</summary>
    public string IconColor { get; private set; } = "Blue";

    /// <summary>Obtient ou définit si la boîte de dialogue est actuellement visible/active.</summary>
    public bool IsActive
    {
        get => _isActive;
        set => this.RaiseAndSetIfChanged(ref _isActive, value);
    }


    /// <summary>
    /// Constructeur privé pour initialiser les commandes réactives.
    /// </summary>
    private MboxViewModel()
    {
        Bt1Command = ReactiveCommand.Create(
            () => RequestClose?.Invoke(_bt1Result),
            this.WhenAnyValue(x => x.IsButton1Visible)
            ).DisposeWith(_disposables);

        Bt2Command = ReactiveCommand.Create(
            () => RequestClose?.Invoke(_bt2Result),
            this.WhenAnyValue(x => x.IsButton2Visible)
            ).DisposeWith(_disposables);

        Bt3Command = ReactiveCommand.Create(
            () => RequestClose?.Invoke(_bt3Result),
            this.WhenAnyValue(x => x.IsButton3Visible)
            ).DisposeWith(_disposables);
    }

    /// <summary>
    /// Initialise une nouvelle instance de <see cref="MboxViewModel"/> avec les paramètres de configuration.
    /// </summary>
    /// <param name="message">Le message à afficher.</param>
    /// <param name="title">Le titre de la fenêtre.</param>
    /// <param name="buttons">L'énumération définissant le set de boutons.</param>
    /// <param name="icon">L'icône visuelle.</param>

    public MboxViewModel(string message, string title = "", DialogButton buttons = DialogButton.OK, DialogIcon icon = DialogIcon.Info) : this() 
    {
        Message = message;
        Title = title;
        SetButton(buttons);
        SetIcon(icon);
    }

    /// <summary>
    /// Configure les textes et les résultats associés aux boutons selon la configuration choisie.
    /// </summary>
    /// <remarks>
    /// Note : Une désynchronisation est possible si les résultats sont modifiés manuellement sans mettre à jour les textes.
    /// </remarks>
    private void SetButton(DialogButton buttons)
    {
        Tuple<string, string?, string?, DialogResult, DialogResult, DialogResult> config = buttons switch
        {
            DialogButton.OK => new("OK", null, null, DialogResult.OK, DialogResult.None, DialogResult.None),
            DialogButton.OKCancel => new("OK", "Annuler", null, DialogResult.OK, DialogResult.Cancel, DialogResult.None),
            DialogButton.YesNo => new("Oui", "Non", null, DialogResult.Yes, DialogResult.No, DialogResult.None),
            DialogButton.RetryCancel => new("Réessayer", "Annuler", null, DialogResult.Retry, DialogResult.Cancel, DialogResult.None),
            DialogButton.AbortRetryIgnore => new("Abandonner", "Réessayer", "Ignorer", DialogResult.Abort, DialogResult.Retry, DialogResult.Ignore),
            DialogButton.YesNoCancel => new("Oui", "Non", "Annuler", DialogResult.Yes, DialogResult.No, DialogResult.Cancel),
            DialogButton.CancelTryContinue => new("Annuler", "Réessayer", "Continuer", DialogResult.Cancel, DialogResult.Retry, DialogResult.Continue),
            _ => throw new Exception("Configuration de boutons inconnue")
        };

        (Button1Text, Button2Text, Button3Text, _bt1Result, _bt2Result, _bt3Result) = config;

        this.RaisePropertyChanged(nameof(Button1Text));
        this.RaisePropertyChanged(nameof(Button2Text));
        this.RaisePropertyChanged(nameof(Button3Text));
        this.RaisePropertyChanged(nameof(IsButton1Visible));
        this.RaisePropertyChanged(nameof(IsButton2Visible));
        this.RaisePropertyChanged(nameof(IsButton3Visible));
    }

    /// <summary>
    /// Définit les données visuelles (Path SVG et Couleur) de l'icône.
    /// </summary>
    private void SetIcon(DialogIcon icon)
    {
        (IconData, IconColor) = icon switch
        {
            DialogIcon.Info => ("M13,9H11V7H13M13,17H11V11H13M12,2A10,10 0 0,0 2,12A10,10 0 0,0 12,22A10,10 0 0,0 22,12A10,10 0 0,0 12,2Z", "#2196F3"),
            DialogIcon.Error => ("M12,2L1,21H23L12,2M12,17A1,1 0 1,1 11,16A1,1 0 0,1 12,17M11,10H13V15H11V10Z", "#F44336"),
            DialogIcon.Question => ("M12,2A10,10 0 0,1 22,12A10,10 0 0,1 12,22A10,10 0 0,1 2,12A10,10 0 0,1 12,2M12,17A1,1 0 1,0 13,18A1,1 0 0,0 12,17M12,7A3,3 0 0,0 9,10H11A1,1 0 0,1 12,9A1,1 0 0,1 13,10C13,12 10,11.75 10,15H12C12,12.5 15,12.25 15,10A3,3 0 0,0 12,7Z", "#9C27B0"),
            DialogIcon.Success => ("M12,2C6.48,2 2,6.48 2,12C2,17.52 6.48,22 12,22C17.52,22 22,17.52 22,12C22,6.48 17.52,2 12,2M10,17L5,12L6.41,10.59L10,14.17L17.59,6.58L19,8L10,17Z", "#4CAF50"),
            _ => ("", "Black")
        };
    }

}
