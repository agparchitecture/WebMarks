using System;
using System.Collections.Generic;

namespace WebMarks.Services.Datas;


/// <summary>
/// Définit un contrat pour un service de filtrage capable de traiter une collection de données de type <typeparamref name="T"/>.
/// </summary>
/// <typeparam name="T">Le type d'objet à filtrer.</typeparam>
public interface IFilterService<T>
{
    /// <summary>
    /// Obtient la liste des clés ou des mots-clés de motifs (patterns) supportés par ce filtre.
    /// Utile pour identifier quel filtre appliquer selon la saisie utilisateur.
    /// </summary>
    List<string> PatternKeys { get; }

    /// <summary>
    /// Génère une règle de filtrage (prédicat) basée sur un motif textuel.
    /// Cette méthode est optimisée pour une utilisation avec les pipelines réactifs (ex: DynamicData).
    /// </summary>
    /// <param name="pattern">La chaîne de caractères définissant le critère de filtrage.</param>
    /// <returns>Une fonction retournant <c>true</c> si l'objet de type <typeparamref name="T"/> satisfait le critère.</returns>
    Func<T, bool> GetPredicate(string? pattern);

    /// <summary>
    /// Exécute la logique de filtrage sur une liste donnée en fonction d'un motif spécifique.
    /// </summary>
    /// <param name="lst">La liste source d'éléments à filtrer.</param>
    /// <param name="pattern">La chaîne de caractères ou le critère utilisé pour le filtrage.</param>
    /// <returns>Une énumération contenant les éléments qui correspondent au critère de recherche.</returns>
    IEnumerable<T> Execute(IEnumerable<T> lst, string pattern);

}