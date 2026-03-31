
namespace WebMarks.Services.Dialog.Models;


/// <summary>
/// Représente les différentes combinaisons de boutons pouvant être affichées dans une boîte de dialogue.
/// </summary>
public enum DialogButton
{
    /// <summary> La boîte de message contient un bouton OK. </summary>
    OK,

    /// <summary> La boîte de message contient les boutons OK et Annuler. </summary>
    OKCancel,

    /// <summary> La boîte de message contient les boutons Oui et Non. </summary>
    YesNo,

    /// <summary> La boîte de message contient les boutons Réessayer et Annuler. </summary>
    RetryCancel,

    /// <summary> La boîte de message contient les boutons Abandonner, Réessayer et Ignorer. </summary>
    AbortRetryIgnore,

    /// <summary> La boîte de message contient les boutons Oui, Non et Annuler. </summary>
    YesNoCancel,

    /// <summary> La boîte de message contient les boutons Annuler, Réessayer et Continuer. </summary>
    CancelTryContinue
}
