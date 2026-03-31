
namespace WebMarks.Services.Dialog.Models;

/// <summary>
/// Représente la configuration d'une boîte de dialogue utilisateur.
/// </summary>
/// <param name="Message">Le texte principal à afficher dans le corps de la boîte de dialogue.</param>
/// <param name="Title">Le titre affiché dans la barre de titre de la fenêtre.</param>
/// <param name="Buttons">La combinaison de boutons à afficher (par défaut : OK).</param>
/// <param name="Icon">L'icône visuelle illustrant la nature du message (par défaut : Info).</param>
public record DialogMessage(
    string Message,
    string Title = "",
    DialogButton Buttons = DialogButton.OK,
    DialogIcon Icon = DialogIcon.Info
);
