using System.Diagnostics;
using ReactiveUI;


namespace WebMarks.Models;

/// <summary>
/// Représente un domaine spécifique avec sa configuration d'hôte et un compteur associé.
/// </summary>
[DebuggerDisplay("{HostInfo != null ? HostInfo.Domain : \"(No Host)\"} - Nb:{Nb}")]
public class Domain : UrlBase
{
    private int _nb = -1;


    /// <summary>
    /// Obtient ou définit le nombre (identifiant ou compteur) associé à ce domaine.
    /// </summary>
    public int Nb
    {
        get => _nb;
        protected set => this.RaiseAndSetIfChanged(ref _nb, value);
    }



    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="Domain"/> avec une URL, un compteur optionnel et un état de vérification.
    /// </summary>
    /// <param name="url">L'URL source du domaine. à introduire sous le format https://(www.)nom.domaine.tld</param>
    /// <param name="nbMark">La valeur initiale du compteur (assignée uniquement si elle est supérieure ou égale à 0). La valeur par défaut est -1.</param>
    /// <param name="check">L'objet de vérification d'URL optionnel (ignoré si <c>null</c>).</param>
    public Domain(string url, int nbMark = -1, UrlCheck? check = null) : base(url, check)
    {
        if (nbMark >= 0)
            Nb = nbMark;
    }

    /// <summary>
    /// Incrémente le compteur <see cref="Nb"/> de la valeur spécifiée.
    /// </summary>
    /// <param name="i">La valeur à ajouter.</param>
    public void Add(int i) => Nb += i;

    /// <summary>
    /// Décrémente le compteur <see cref="Nb"/> de la valeur spécifiée.
    /// </summary>
    /// <param name="i">La valeur à soustraire.</param>
    public void Remove(int i) => Nb -= i;


    /// <summary>
    /// Crée un Domain depuis une url
    /// </summary>
    /// <param name="url">string définissant le lien url</param>
    /// <returns></returns>
    public static Domain FromUrl(string url) => new(url);

    /// <summary>
    /// Crée un Domain vode
    /// </summary>
    /// <returns></returns>
    public static Domain EmptyDomain() => new("Empty domain");

}