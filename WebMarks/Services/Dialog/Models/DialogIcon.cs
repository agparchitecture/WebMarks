
namespace WebMarks.Services.Dialog.Models;


/// <summary>
/// Représente les types d'icônes visuelles affichables dans une boîte de dialogue.
/// </summary>
public enum DialogIcon
{
    /// <summary> Icône d'information standard (généralement bleue). </summary>
    Info,

    /// <summary> Icône d'erreur ou d'arrêt critique (généralement rouge). </summary>
    Error,

    /// <summary> Icône d'interrogation pour les demandes de confirmation (généralement violette ou bleue). </summary>
    Question,

    /// <summary> Icône de confirmation de réussite d'une opération (généralement verte). </summary>
    Success,

    /// <summary> Icône d'avertissement pour signaler un risque potentiel (généralement orange ou jaune). </summary>
    Warning

    /*    None = 0,
    Battery,
    Database,
    Error,
    Folder,
    Forbidden,
    Info,
    Plus,
    Question,
    Setting,
    SpeakerLess,
    SpeakerMore,
    Stop,
    Stopwatch,
    Success,
    Warning,
    Wifi,*/
}