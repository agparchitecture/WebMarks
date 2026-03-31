using System;
using System.Linq;
using System.Net;

using WebMarks.Core.UrlHelpers;


namespace WebMarks.Models;

/* FIXME : Test unitaire à faire...
Terme 	Exemple / Valeur	        Description
Authority	www.mon-service.co.uk:443	Le nom d'hôte + le port (si différent du port par défaut ou spécifié).
Host	    www.mon-service.co.uk	    Uniquement le nom de domaine ou l'adresse IP, sans le port ni le protocole.
DomainName	mon-service.co.uk	        Le domaine "enregistrable" (SLD + TLD). Nécessite une analyse de la Public Suffix List.
MainDomain	mon-service	                La partie principale du nom de domaine, excluant les extensions et sous-domaines.
IsRoot	    false	                    Indique généralement si l'URL pointe vers la racine du domaine (ici false à cause de /accueil).
IsSecure	true	                    Retourne vrai si le protocole est https (port 443) ou un autre schéma sécurisé.
IsIp	    false	                    Vrai si l'hôte est une adresse IP (ex: 192.168.1.1) au lieu d'un nom DNS.
IsDarkNet	false	                    Indique si le TLD appartient au Darknet (ex: .onion ou .i2p)
*/

//A FAIRE en evolutrion
//TLDExtractor
//NAgerPublic : https://github.com/nager/Nager.PublicSuffix
/*    Parts of a Domain
Fully Qualified Domain Name(FQDN)  Top Level Domain(TLD)  Domain Subdomain
blog.google.com com google  blog
22.cn cn  22
www.volkswagen.de de  volkswagen www
www.amazon.co.uk    co.uk amazon  www
www.wikipedia.org   org wikipedia   www*/


public enum DomainLabel
{
    Autorithy,
    Host,
    DomaineName,
    Domain,
    Url
}


public record HostInfo
{
    /// <summary> Indique si l'hôte est une adresse spécifique des browsers comme : "about:config, moz-extension:, file:, ..." </summary>
    public bool IsSPecific { get; init; } = true;

    /// <summary> Obtient l'autorité (hôte + port). Exemple : "www.site.co.uk:8080" </summary>
    public string Authority { get; init; } = "Undefined";

    /// <summary> Obtient le nom d'hôte. Exemple : "www.site.co.uk" </summary>
    public string Host { get; init; } = "Undefined";

    /// <summary> Obtient le nom de domaine enregistrable (SLD + TLD). Exemple : "site.co.uk" </summary>
    public string DomainName { get; init; } = "Undefined";

    /// <summary> Obtient le nom principal du domaine. Exemple : "site" </summary>
    public string Domain { get; init; } = "Undefined";

    /// <summary> Indique si l'hôte est une adresse IP brute. </summary>
    public bool IsIP { get; init; } = false;

    /// <summary> Indique si le domaine appartient au DarkNet (.onion, .i2p). </summary>
    public bool IsDarkNet { get; init; } = false;

    public bool IsEmpty => IsSPecific && Domain == "Undefined";


    public HostInfo Copy()
        => this with { };


    public static HostInfo CreateEmpty()
        => new();

    public static HostInfo CreateFromUrl(string url) //FIXME : a developper et gérer exception.
    {
        if (string.IsNullOrWhiteSpace(url))
            return CreateDefaut();

        if (UrlInfoHelper.IsSpecificUrl(url, out _))
            return CreateSpecifique(url);

        // Normalisation minimale pour le parsing
        if (!url.Contains("://")) url = "https://" + url;

        return CreateFromUri(new Uri(url)); //FIXME : plantye sur adresse mal formattée + vérifier si adresse spécifique sinon ca va planter....*/
    }

    public static string DomainFromUrlm(string url)
    {
        HostInfo temp = CreateFromUrl(url);
        return temp.Host;
    }

    public static HostInfo CreateFromUri(Uri uri)
    {
        var isIp = IPAddress.TryParse(uri.Host, out _);

        // Extraction du domaine (Logique gérant les TLD doubles courants)
        var parts = uri.Host.Split('.');
        string domainName = uri.Host;
        string mainDomain = uri.Host;

        if (!isIp && parts.Length >= 2)
        {
            // Vérification sommaire pour les extensions en deux parties (ex: .co.uk, .com.fr)
            // Pour une précision parfaite, utilisez le package NuGet 'Nager.PublicSuffix'
            bool isDoubleTld = parts.Length >= 3 && parts[^2].Length <= 3 && parts[^1].Length <= 3;
            int takeParts = isDoubleTld ? 3 : 2;

            var domainSegments = parts.TakeLast(Math.Min(parts.Length, takeParts)).ToArray();
            domainName = string.Join(".", domainSegments);
            mainDomain = domainSegments[0];
        }

        return new()
        {
            IsSPecific = false, //FIXME : à corriger
            Authority = uri.Authority,
            Host = uri.Host,
            DomainName = domainName, //FIXME : a revoir 
            Domain = mainDomain, //FIXME : a revoir 
            IsIP = isIp,
            IsDarkNet = uri.Host.EndsWith(".onion") || uri.Host.EndsWith(".i2p")
        };
    }

    public static HostInfo CreateDefaut() => new();

    public static HostInfo CreateSpecifique(string url)
    => new()
    {
        IsSPecific = true,
        Authority = "Unspecified",
        Host = url,
        DomainName = url,
        Domain = url,
        IsIP = false,
        IsDarkNet = false
    };

}