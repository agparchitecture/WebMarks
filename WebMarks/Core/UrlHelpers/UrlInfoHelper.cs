/* http://www.subdomain.domain.com:80/exemple/ex1/ex2/exn/fichier.ext?cle1=Valeur1&cle2=valeur2clen=valeurn#ancredansdocument
* protocol: http://
* nom de domaine : www.subdomaine.Domaine.com
* composant 1 (.) : Domaine
* composant 2 (.): subdomaine
* TLD (.): com
* port (:): 80
* chemin : exemple/ex1/ex2/exn/fichier.ext
* fichier : fichier.ext
* paramètres (& - séparateur & ou ;) : cle1=Valeur1&cle2=valeur2clen=valeurn
* ancre (#):  ancredansdocument
* 
*   foo://example.com:8042/over/there?name=ferret#nose
*   \_/   \_________/ \__/\_________/\__________/ \__/
*    |         |        |     |           |        |
*  scheme    host     port   path       query   fragment(Ancre)
*/


using System;


namespace WebMarks.Core.UrlHelpers;

internal static class UrlInfoHelper
{
    public static readonly string[] SpecificSchemes = ["Empty", "Empty domain", "about:config", "about:profil", "about", "moz-extension", "view-source", "file"];


    /// <summary>
    /// Check if a url is valid
    /// </summary>
    /// <param name="url"></param>
    /// <returns>true url is valid else false</returns>
    public static bool UrlIsValid(string url)
        => Uri.TryCreate(url, UriKind.Absolute, out _);


    /// <summary>
    /// Check if a url is a IP
    /// </summary>
    /// <param name="url"></param>
    /// <returns>true if is IP</returns>
    public static bool IsIP(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
        {
            if (uri is null) return false;

            if (uri.HostNameType is UriHostNameType.IPv4 || uri.HostNameType is UriHostNameType.IPv6)
                return true;
        }

        return false;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="url"></param>
    /// <returns></returns>
    public static bool IsSpecificUrl(string url, out string content)
    {
        content = string.Empty;

        string? cleanedUrl = url?.Trim();

        if (string.IsNullOrEmpty(cleanedUrl))
        {
            content = "Empty url";
            return true;
        }

        foreach (var prefix in SpecificSchemes)
        {
            if (cleanedUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                content = prefix;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// says if a url come from the darkweb
    /// </summary>
    /// <param name="url"></param>
    /// <returns></returns>
    public static bool IsFromDarkWeb(string url)
    {
        string tld = DomaineInfoHelper.GetTld(url);
        return string.Equals(tld, "onion", StringComparison.OrdinalIgnoreCase);
    }


    public static bool IsFile(string url)
        => url.StartsWith("file:", StringComparison.OrdinalIgnoreCase);


    public static bool IsRootDomain(string url)
    {
        //FIXME : à impàlémenter
        return true;
    }










    /*


            public string Authority
            {
                get
                {
                    if (IsIP)
                        return HostName;
                    return DomaineHlp.GetAuthority(_url);
                }
            }

            public string MainDomain
            {
                get
                {
                    if (IsIP)
                        return HostName;

                    return DomaineHlp.GetMainDomain(Url);
                }
            }
            public string MainDomainLink
            {
                get
                {
                    if (IsIP)
                        return HostNameLink;

                    return DomaineHlp.GetScheme(_url) + "://" + MainDomain;
                }
            }





            public string HostName { get => DomaineHlp.GetHost(Url); }
            public string HostNameLink { get => DomaineHlp.GetScheme(_url) + "://" + HostName; }
            public string[] AllDomainsLink { get => DomaineHlp.ExtractAllDomains(Url); }
            public string RevHost { get => UrlHlp.GetRevHost(_url); }

            public bool HasSubDomaine
            {
                get
                {
                    if (IsIP)
                        return false;

                    return DomaineHlp.HasSubDomain(_url);
                }
            }

            public bool IsDarkNet { get => UrlHlp.IsFromDarkWeb(_url) || Url.IndexOf(".i2p", StringComparison.OrdinalIgnoreCase) >= 0; }
            public bool IsHttps { get => _url.StartsWith("https:", StringComparison.OrdinalIgnoreCase); }
            public bool IsIP { get; private set; }
            public string SubDomaineName //FIXME : Plutot faire hostname - maindomain
            {
                get
                {
                    if (IsIP || !HasSubDomaine)
                        return string.Empty;

                    return DomaineHlp.GetSubDomain(_url);
                }
            }

            public bool ToHttps()
            {
                if (!Url.StartsWith("http:", StringComparison.OrdinalIgnoreCase))
                    return false;

                Url.Replace("http:", "https:"); //FIXME : QUID if uppercase
                return true;
            }

            public bool UrlIsDomain()
            {
                bool isRoot = IsRootUrl(_url);

                if (isRoot)
                {
                    return true;
                    //Console.WriteLine("L'adresse URL est la racine du site.");
                }
                else
                {
                    return false;
                    //Console.WriteLine("L'adresse URL n'est pas la racine du site.");
                }
            }



        public static bool IsRootUrl(string url)
        {
            if (url.Contains("?"))
                return false;

            if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
            {
                // --- Vérifier si le chemin de l'URL est vide ou contient uniquement un "/"
                return string.IsNullOrEmpty(uri.AbsolutePath) || /*(*/ /*uri.AbsolutePath == "/";
            }

            return false; // --- L'URL n'est pas valide
        }



        public string UlrWithoutScheme { get => GetUrlWithoutScheme(_url); }

        public static string? GetUrlWithoutScheme(string url)
        {
            Uri uri;
            if (Uri.TryCreate(url, UriKind.Absolute, out uri))
            {
                // --- Retourner l'URL sans le schéma
                return "//" + uri.Authority + uri.PathAndQuery;
            }

            return null; // --- L'URL n'est pas valide
        }
    */

    public static string ToHttps(string url)
    {
        if (url.StartsWith("http://"))
            return "https://" + url[7..];

        return url;
    }

    public static string ToHttp(string url)
    {
        if (url.StartsWith("https://"))
            return "http://" + url[8..];

        return url;
    }


}
