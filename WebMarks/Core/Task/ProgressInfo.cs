
namespace WebMarks.Core.TaskProedure;


/// <summary>
/// Représente l'état d'avancement d'une opération numérique simple.
/// </summary>
/// <param name="Current">La valeur actuelle de progression.</param>
/// <param name="Total">La valeur cible finale (doit être différente de zéro).</param>
/// <param name="Ex">L'exception éventuelle survenue durant le processus.</param>
public record ProgressInfo(int Current, int Total, System.Exception? Ex = null)
{
    /// <summary>
    /// Indique si une erreur est survenue durant le processus.
    /// </summary>
    public bool HasError => Ex is not null;

    /// <summary>
    /// Obtient le message d'erreur associé à l'exception, si elle existe.
    /// </summary>
    public string Message => Ex?.Message ?? string.Empty;

    /// <summary>
    /// Calcule le pourcentage d'avancement (de 0 à 100).
    /// </summary>
    public double Percentage => Total == 0 ? 0 : (double)Current / Total * 100;
}

/// <summary>
/// Représente l'état d'avancement d'une opération liée à un objet spécifique.
/// </summary>
/// <typeparam name="T">Le type de l'élément en cours de traitement.</typeparam>
/// <param name="Item">L'objet ou la donnée actuellement traité(e).</param>
/// <param name="Current">L'indice ou la position actuelle (transmis au parent).</param>
/// <param name="Total">Le nombre total d'éléments (transmis au parent).</param>
/// <param name="Ex">L'exception liée à cet élément spécifique (transmise au parent).</param>
public record ProgressInfo<T>(T Item, int Current, int Total, System.Exception? Ex = null) 
    : ProgressInfo(Current, Total, Ex)
{
    // Les propriétés Percentage, HasError et Message sont héritées de ProgressInfo.
}
