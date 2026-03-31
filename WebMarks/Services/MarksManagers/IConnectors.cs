using System.Collections.Generic;

using WebMarks.Models;

namespace WebMarks.Services.MarksManagers;

/// <summary>
/// Définit les opérations de récupération des dossiers de marque-pages.
/// </summary>
public interface IFoldersConnector
{
    /// <summary>
    /// Récupère la liste de tous les dossiers avec le décompte des éléments qu'ils contiennent.
    /// </summary>
    /// <returns>Une liste d'objets <see cref="Folder"/>.</returns>
    List<Folder> GetDirectoriesWithCount();
}

/// <summary>
/// Définit les opérations de recherche et de filtrage des marque-pages.
/// </summary>
public interface IMarksConnector
{
    /// <summary>
    /// Récupère les marque-pages contenus dans un dossier spécifique.
    /// </summary>
    /// <param name="folder">Le dossier source.</param>
    /// <returns>Une liste de <see cref="Mark"/> appartenant au dossier.</returns>
    List<Mark> FromFolder(Folder folder);

    /// <summary>
    /// Récupère les marque-pages contenus dans une collection de dossiers.
    /// </summary>
    /// <param name="folder">La liste des dossiers sources.</param>
    /// <returns>Une liste consolidée de <see cref="Mark"/>.</returns>
    List<Mark> FromFolders(IEnumerable<Folder> folder);

    /// <summary>
    /// Récupère les marque-pages associés à un domaine spécifique (ex: google.com).
    /// </summary>
    /// <param name="domain">Le domaine cible.</param>
    /// <returns>Une liste de <see cref="Mark"/> correspondant au domaine.</returns>
    List<Mark> FromDomain(Domain domain);

    /// <summary>
    /// Recherche des marque-pages basés sur une chaîne de caractères (titre, URL, etc.).
    /// </summary>
    /// <param name="search">Le texte à rechercher.</param>
    /// <returns>Une liste de <see cref="Mark"/> correspondant aux critères de recherche.</returns>
    List<Mark> Fromsearch(string search);
}

/// <summary>
/// Définit les opérations liées à la gestion des domaines de marque-pages.
/// </summary>
public interface IDomainsConnector
{
    // Interface actuellement vide : prête pour de futures méthodes de gestion de domaines.
}

