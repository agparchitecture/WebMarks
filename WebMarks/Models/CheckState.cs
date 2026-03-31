using System.ComponentModel;
using System.ComponentModel.DataAnnotations;


namespace WebMarks.Models;


/// <summary>
/// Représente les différents états possibles d'un processus de vérification.
/// </summary>
public enum CheckState
{
    /// <summary> L'état est inconnu ou non défini. </summary>
    [Description("Inconnu"), Display(Name = "État inconnu")]
    Unknown,

    /// <summary> La vérification est en attente de lancement. </summary>
    [Description("En attente"), Display(Name = "En attente")]
    Waiting,

    /// <summary> Le processus a été initialisé. </summary>
    [Description("Démarré"), Display(Name = "Démarré")]
    Started,

    /// <summary> La vérification est actuellement en cours de traitement. </summary>
    [Description("En cours"), Display(Name = "En cours de traitement")]
    InProgress,

    /// <summary> L'opération a été annulée par l'utilisateur ou le système. </summary>
    [Description("Annulé"), Display(Name = "Annulé")]
    Canceled,

    /// <summary> Une erreur est survenue durant le processus. </summary>
    [Description("Erreur"), Display(Name = "Échec (Erreur)")]
    Error,

    /// <summary> La vérification s'est terminée avec succès. </summary>
    [Description("Terminé"), Display(Name = "Terminé avec succès")]
    Finish
}
