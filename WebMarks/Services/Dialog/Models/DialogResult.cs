
namespace WebMarks.Services.Dialog.Models;


/// <summary>
/// Représente les différents résultats possibles d’une boîte de dialogue.
/// </summary>
public enum DialogResult
{
#if DEBUG
    Debug,
#endif

    /// <summary> Aucun résultat (par défaut ou indéfini). </summary>
    None,

    /// <summary> L’utilisateur a cliqué sur OK. </summary>
    OK,

    /// <summary> L’utilisateur a cliqué sur Annuler. </summary>
    Cancel,

    /// <summary> L’utilisateur a cliqué sur Abandonner. </summary>
    Abort,

    /// <summary> L’utilisateur a cliqué sur Réessayer. </summary>
    Retry,

    /// <summary> L’utilisateur a cliqué sur Ignorer. </summary>
    Ignore,

    /// <summary> L’utilisateur a cliqué sur Oui. </summary>
    Yes,

    /// <summary> L’utilisateur a cliqué sur Non. </summary>
    No,

    /// <summary> L’utilisateur a demandé de réessayer l’opération. </summary>
    TryAgain,

    /// <summary> L’utilisateur a choisi de continuer l’opération. </summary>
    Continue
}

