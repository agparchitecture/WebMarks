using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using WebMarks.Services.Dialog.Models;


namespace WebMarks.Services.Dialog;

/// <summary>
/// Service de gestion des boîtes de dialogue, des notifications et de l'interaction avec le système de fichiers.
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// Accès statique rapide à une instance par défaut du service.
    /// </summary>
    static IDialogService? Quick { get; }

    /// <summary>
    /// Affiche une boîte de dialogue basée sur un objet de configuration <see cref="Dialog"/>.
    /// </summary>
    /// <param name="dialog">La configuration de la boîte de dialogue.</param>
    /// <param name="view">Le type d'affichage par défaut valeur demandé par le service.</param>
    /// <returns>Le résultat de l'interaction utilisateur sous forme de <see cref="DialogResult"/>.</returns>
    Task<DialogResult> ShowMessageAsync(DialogMessage dialog, DialogViewType view = DialogViewType.Service);

    /// <summary>
    /// Affiche une boîte de dialogue à partir de paramètres individuels.
    /// </summary>
    /// <param name="message">Le message à afficher.</param>
    /// <param name="title">Le titre de la fenêtre.</param>
    /// <param name="buttons">Les boutons à proposer.</param>
    /// <param name="icon">L'icône à afficher.</param>
    /// <param name="view">Le type d'affichage par défaut valeur demandé par le service.</param>
    /// <returns>Le bouton cliqué par l'utilisateur.</returns>
    Task<DialogResult> ShowMessageAsync(string message, string title = "", DialogButton buttons = DialogButton.OK,
                                        DialogIcon icon = DialogIcon.Info, DialogViewType view = DialogViewType.Service);

    /// <summary>
    /// Affiche une boîte d'information simple.
    /// </summary>
    Task InfoAsync(string message, string title = "Information", DialogViewType view = DialogViewType.Service);

    /// <summary>
    /// Affiche une boîte de dialogue d'erreur.
    /// </summary>
    Task ErrorAsync(string message, string title = "Erreur", DialogViewType view = DialogViewType.Service);

    /// <summary>
    /// Demande une confirmation simple (Oui/Non) à l'utilisateur.
    /// </summary>
    /// <remarks>FIXME : Une option 'Annuler' devrait être ajoutée.</remarks>
    /// <returns><c>true</c> si l'utilisateur confirme, sinon <c>false</c>.</returns>
    Task<bool> ConfirmAsync(string message, string title = "Confirmation", DialogViewType view = DialogViewType.Service);

    /// <summary>
    /// Ouvre une boîte de dialogue de sélection de fichiers.
    /// </summary>
    /// <param name="options">Options de filtrage et de sélection.</param>
    /// <returns>La liste des fichiers sélectionnés.</returns>
    Task<IReadOnlyList<IStorageFile>> OpenFileAsync(OpenDialogOption? options = null);

    /// <summary>
    /// Ouvre une boîte de dialogue de sauvegarde de fichier.
    /// </summary>
    /// <param name="options">Options de sauvegarde (nom par défaut, extension, etc.).</param>
    /// <returns>Le fichier à créer, ou <c>null</c> si l'opération est annulée.</returns>
    Task<IStorageFile?> SaveFileAsync(SaveDialogOption? options = null);

    /// <summary>
    /// Ouvre une boîte de dialogue de sélection de dossier.
    /// </summary>
    /// <param name="title">Titre de la fenêtre de sélection.</param>
    /// <returns>La liste des dossiers sélectionnés, ou <c>null</c> si l'opération est annulée.</returns>
    Task<IReadOnlyList<IStorageFolder>?> SelectFolderAsync(string title = "Sélectionner un dossier");

}
