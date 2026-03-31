
namespace WebMarks.Services.Dialog.Models;

/// <summary>
/// Définit les différents types de couches ou de modes d'affichage pour les fenêtres de dialogue.
/// </summary>
public enum DialogViewType
{
    /// <summary>
    /// Vue définie par le service
    /// </summary>
    Service,

    /// <summary>
    /// Fenêtres standards du système d'exploitation ou de l'application.
    /// </summary>
    //Windows,

    /// <summary>
    /// Fenêtres modales qui bloquent l'interaction avec le reste de l'interface jusqu'à leur fermeture.
    /// </summary>
    ModalWindows,

    /// <summary>
    /// Contenu affiché en superposition (overlay) sur l'interface actuelle.
    /// </summary>
    Overlay
}
