using System;
using System.Collections.Generic;
using System.Linq;
using WebMarks.Models;

namespace WebMarks.Services.Datas;


/// <summary>
/// Service de filtrage pour les entités <see cref="Domain"/>.
/// Propose des filtres prédéfinis via un dictionnaire ou des filtres dynamiques basés sur des préfixes.
/// </summary>
public class DomainsFilterService : IFilterService<Domain>
{
    /// <summary>
    /// Liste des clés de filtrage fixes disponibles dans le dictionnaire interne.
    /// </summary>
    public List<string> PatternKeys => [.. _definedPattern.Keys];

    /// <summary>
    /// Dictionnaire de prédicats fixes mappés par mots-clés (insensible à la casse).
    /// </summary>
    private readonly Dictionary<string, Func<Domain, bool>> _definedPattern = new(StringComparer.OrdinalIgnoreCase)
    {
        { "NONE", _ => true },
        { "CHECKED", x => x.Check?.IsChecked ?? false },
        { "!CHECKED", x => !(x.Check?.IsChecked ?? false) },
        { "REDIR", x => x.Check?.IsRedirected ?? false },
        { "!REDIR", x => !(x.Check?.IsRedirected ?? false) },
        //TODO : complèter les filtres
    };

    /// <summary>
    /// Génère un prédicat de filtrage (règle booléenne) basé sur la chaîne de caractère fournie.
    /// </summary>
    /// <param name="pattern">Le texte de recherche ou le mot-clé de filtrage (ex: "CHECKED", "=404", ">10").</param>
    /// <returns>Une fonction prenant un <see cref="Domain"/> et retournant vrai s'il correspond au filtre.</returns>
    public Func<Domain, bool> GetPredicate(string? pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return _definedPattern["NONE"];

        // A. Recherche dans le dictionnaire (Clés fixes comme "CHECKED")
        if (_definedPattern.TryGetValue(pattern, out var func))
            return func;

        // B. Logique dynamique (Patterns avec préfixes)

        // Règle "=valeur" : recherche une égalité stricte sur le nombre (ex: "=404")
        if (pattern.StartsWith('='))
            return x => x.Nb.ToString() == pattern[1..];

        // Règle ">valeur" : recherche les domaines dont le nombre est supérieur au seuil
        if (pattern.StartsWith('>') && int.TryParse(pattern[1..], out int min))
            return x => x.Nb > min;

        // Règle "<valeur" : recherche les domaines dont le nombre est inférieur au seuil
        if (pattern.StartsWith('<') && int.TryParse(pattern[1..], out int max))
            return x => x.Nb < max;

        // C. Recherche par défaut : vérifie si l'URL contient la chaîne saisie (insensible à la casse)
        return x => x.Url.Contains(pattern, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Applique un filtre sur une collection complète de domaines.
    /// </summary>
    /// <param name="lst">La collection source à filtrer.</param>
    /// <param name="pattern">Le critère de filtrage.</param>
    /// <returns>Une énumération des domaines correspondants au critère.</returns>
    public IEnumerable<Domain> Execute(IEnumerable<Domain> lst, string pattern)
    {
        var predicate = GetPredicate(pattern);
        return lst.Where(predicate);
    }
}