using System;

using WebMarks.Core.UrlHelpers;


namespace WebMarks.Models;

/// <summary>
/// Représente les métadonnées extraites d'une adresse URI.
/// </summary>
public record UrlMetadata
{
    public HostInfo HostInfo { get; init; } = HostInfo.CreateEmpty();

    /// <summary> Indique si l'URL pointe vers la racine du serveur (pas de chemin ni de query). </summary>
    public bool IsRoot { get; init; } = false;

    /// <summary> Indique si l'URL utilise un protocole sécurisé (HTTPS). </summary>
    public bool IsSecure { get; init; } = false;

    public bool IsLocalFileLink { get; init; } = false;



    /// <summary>
    /// Analyse une chaîne URL pour générer ses métadonnées.
    /// </summary>
    /// <param name="url">L'adresse URL à analyser.</param>
    /// <returns>
    /// Une instance de <see cref="UrlMetadata"/>.
    /// null si url est IsNullOrWhiteSpace
    /// </returns>
    public static UrlMetadata? FromUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        if (UrlInfoHelper.IsSpecificUrl(url, out _))
            return CreateSpecifique(url);

        // Normalisation minimale pour le parsing
        if (!url.Contains("://")) url = "http://" + url;

        return FromUri(new Uri(url));
    }

    /// <summary>
    /// Extrait les métadonnées à partir d'un objet <see cref="Uri"/>.
    /// </summary>
    /// <param name="uri">L'objet Uri source.</param>
    /// <returns>Une instance de <see cref="UrlMetadata"/>.</returns>
    public static UrlMetadata FromUri(Uri uri, HostInfo? hostInfo = null)
    {
        return new UrlMetadata
        {
            HostInfo = hostInfo?.Copy() ?? HostInfo.CreateFromUri(uri),
            IsRoot = uri.AbsolutePath == "/" && string.IsNullOrEmpty(uri.Query),
            IsSecure = uri.Scheme == Uri.UriSchemeHttps,
        };
    }

    /// <summary>
    /// Génère les métadata d'une url spécifique d'un web browser (exemple : about:newtab) 
    /// </summary>
    /// <returns>Une instance de <see cref="UrlMetadata"/>.</returns>
    private static UrlMetadata CreateSpecifique(string url, HostInfo? hostInfo = null)
        => new()
        {
            HostInfo = hostInfo?.Copy() ?? new()
            {
                IsSPecific = true,
                Authority = "Unspecified",
                Host = url,
                DomainName = url,
                Domain = url,
                IsIP = false,
                IsDarkNet = false
            },
            IsRoot = false,
            IsSecure = false,
            IsLocalFileLink = url.StartsWith("file://")
        };

}
