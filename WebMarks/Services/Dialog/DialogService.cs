using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using WebMarks.Services.Dialog.Models;
using WebMarks.Services.Dialog.Views;

namespace WebMarks.Services.Dialog;

/// <summary>
/// Implémentation concrète du service de dialogue utilisant MsBox.Avalonia et le StorageProvider d'Avalonia.
/// </summary>
public class DialogService : IDialogService
{
    private DialogViewType _mode = DialogViewType.ModalWindows;

    /// <summary>
    /// Hôte global pour l'affichage des dialogues en overlay (incrustés dans l'UI).
    /// </summary>
    public static IOverlayHost? OverlayHost { get; set; }

    /// <summary>
    /// Obtient ou définit si le service doit tenter d'utiliser l'overlay avant de basculer sur une fenêtre native.
    /// </summary>
    public DialogViewType Mode
    {
        get => _mode;
        set
        {
            if (value == DialogViewType.Service) value = DialogViewType.ModalWindows;
            _mode = value;
        }
    }

    /// <summary>
    /// Crée une instance "jetable" du service pour un usage immédiat (Debug ou appels rapides).
    /// </summary>
    public static IDialogService Quick => new DialogService();


    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="DialogService"/>.
    /// </summary>
    public DialogService() { }


    #region Messages

    /// <inheritdoc />
    /// <remarks>FIXME : Méthode en cours de finalisation.</remarks>
    public async Task<DialogResult> ShowMessageAsync(string message, string title = "",
                                                        DialogButton buttons = DialogButton.OK,
                                                        DialogIcon icon = DialogIcon.Info,
                                                        DialogViewType view = DialogViewType.Service)
    {
        var host = GetCurrentOverlayHost();
        var vm = new MboxViewModel(message, title, buttons, icon);

        if (view == DialogViewType.Overlay && host != null)
            return await host.ShowOverlayAsync(vm);

        // Fallback
        return await ShowWindow(vm);
    }

    /// <inheritdoc />
    public async Task<DialogResult> ShowMessageAsync(DialogMessage dialog, DialogViewType view = DialogViewType.Service)
        => await ShowMessageAsync(dialog.Message, dialog.Title, dialog.Buttons, dialog.Icon, view);

    #endregion

    #region Fichiers & Dossiers (via StorageProvider)

    /// <inheritdoc />
    public async Task<IReadOnlyList<IStorageFile>> OpenFileAsync(OpenDialogOption? options = null)
    {
        var owner = GetActiveWindow();
        if (owner == null) return [];

        options ??= new OpenDialogOption();
        return await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = options.Title,
            AllowMultiple = options.MultiSelect,
            FileTypeFilter = options.GetFileType()
        });
    }

    /// <inheritdoc />
    public async Task<IStorageFile?> SaveFileAsync(SaveDialogOption? options = null)
    {
        var owner = GetActiveWindow();
        if (owner == null) return null;

        options ??= new SaveDialogOption();
        return await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = options.Title,
            FileTypeChoices = options.GetFileType(),
            SuggestedFileName = options.DefaultFileName
        });
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<IStorageFolder>?> SelectFolderAsync(string title = "Sélectionner un dossier")
    {
        var owner = GetActiveWindow();
        if (owner == null) return null;

        return await owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false
        });
    }

    #endregion


    #region api interne

    private async Task<DialogResult> ShowWindow(MboxViewModel vm)
    {
        var mboxWindow = new MboxWindow();
        var owner = GetActiveWindow();

        if (owner == null)
        {
            mboxWindow.Show(); // Fallback si pas de fenêtre active
            return DialogResult.None;
        }

        // On utilise notre méthode personnalisée
        // On doit s'assurer que la fenêtre se ferme quand le VM demande la fermeture
        vm.RequestClose += _ => mboxWindow.Close();

        return await mboxWindow.ShowDialogCustom(owner, vm);
    }

    /// <summary>
    /// Récupère la fenêtre actuellement active ou la fenêtre principale de l'application.
    /// </summary>
    private Window? GetActiveWindow()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            return desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;

        return null;
    }

    /// <summary>
    /// Tente de trouver un hôte d'overlay dans la fenêtre active (soit la fenêtre elle-même, soit un contrôle enfant).
    /// </summary>
    private IOverlayHost? GetCurrentOverlayHost()
    {
        var activeWin = GetActiveWindow();
        if (activeWin is IOverlayHost host) return host;

        return activeWin?.GetVisualDescendants().OfType<IOverlayHost>().FirstOrDefault();
    }

    #endregion

    #region Helpers

    /// <inheritdoc />
    public async Task InfoAsync(string message, string title = "Information", DialogViewType view = DialogViewType.Service)
        => await ShowMessageAsync(message, title, DialogButton.OK, DialogIcon.Info, view);

    /// <inheritdoc />
    public async Task ErrorAsync(string message, string title = "Erreur", DialogViewType view = DialogViewType.Service)
        => await ShowMessageAsync(message, title, DialogButton.OK, DialogIcon.Info, view);

    /// <inheritdoc />
    public async Task<bool> ConfirmAsync(string message, string title = "Confirmation", DialogViewType view = DialogViewType.Service)
        => await ShowMessageAsync(message, title, DialogButton.OK, DialogIcon.Info, view) == DialogResult.Yes;

    #endregion
}
