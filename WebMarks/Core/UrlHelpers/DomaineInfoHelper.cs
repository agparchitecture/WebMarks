/* http://www.subdomaine.domaine.com
 * scheme: http://
 * nom de domaine : subdomaine.Domaine.com
 * composant 1 (.) : Domaine
 * composant 2 (.): subdomaine
 * TLD (.): com
 *
 *   foo://example.com
 *         \_____/ \_/
 *        Societe   TLD
 *   \_/   \_________/
 *    |         |
 *  scheme    host
 */

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;



namespace WebMarks.Core.UrlHelpers;

/// <summary>
/// Some tools for host of an url
/// </summary>
internal static class DomaineInfoHelper
{
    // EVO
    // utiliser une biblio privée pour gestion DNS avec spécification du serveur DNS => actuellement depuis DNS de la machine



































    /// <summary>
    /// Get host of a url
    /// </summary>
    /// <param name="url"></param>
    /// <returns>TODO : </returns>
    public static string GetHost(string url)
    {
        if (string.IsNullOrEmpty(url))
            return "- NO URL -";

        string result;

        try //FIXME: URI FROM DOMAINE ISN'T CONFORM
        {
            if (UrlInfoHelper.IsSpecificUrl(url, out string sch))
                return sch;

            Uri uri = new(url);
            result = uri.Host;

            if (string.IsNullOrEmpty(result))
                result = "- No Host -";

            return result;
        }
        catch (Exception ex)
        {
            return "ERREUR: " + ex.Message;
        }
    }















    /// <summary>
    /// Get main domain of a url
    /// </summary>
    /// <remarks>we assume that the first value before first point is only the subdomain</remarks>
    /// <returns></returns>
    public static string GetMainDomain_bis(string url)
    {
        string host = GetHost(url);
        string[] parts = host.Split('.');

        switch (parts.Length - 1) // number of point in url
        {
            case 0: //No point special url 
            case 1: // = domain.tld
                return host;
            default: // = www.domain.tld or subdomain.domain.tld or sub1.sub.domain.tld
                     // We assume that sub domain is only first value before first point
                     // or www
                var temp = parts.ToList();
                temp.RemoveAt(0);

                return string.Join(".", temp);
        }
    }

    /// <summary>
    /// Get the authority of a url
    /// </summary>
    /// <param name="url"></param>
    /// <returns></returns>
    public static string GetAuthority(string url)
    {
        string mainDomain = GetMainDomain_bis(url);

        List<string> parts = [.. mainDomain.Split('.')];
        parts.RemoveAt(parts.Count - 1); //Remove value after last point (tld) 

        return string.Join(".", parts);
    }

    /// <summary>
    /// Get tld (com, fr, be, ca, ...) of a url
    /// </summary>
    /// <param name="url"></param>
    /// <returns>string with tld, a string.empty if url is not valid</returns>
    public static string GetTld(string url)
    {
        if (UrlInfoHelper.IsIP(url))
            return string.Empty;

        string temp = GetHost(url);

        if (!temp.Contains('.')) //Specific host
            return string.Empty;

        return temp.Split('.').Last();
    }

    /// <summary>
    /// return if a url has a subdomain
    /// </summary>
    /// <param name="url"></param>
    /// <returns></returns>
    public static bool HasSubDomain(string url)
    {
        if (UrlInfoHelper.IsIP(url))
            return false;

        string host = GetHost(url);
        string[] parts = host.Split('.');

        return (parts.Length - 1) switch // number of point in url
        {
            //No point special url 
            0 or 1 => false,
            // = www.domain.tld or subdomain.domain.tld or sub1.sub.domain.tld
            _ => !string.Equals(parts[0], "www", StringComparison.OrdinalIgnoreCase),//We assume that if value before  first point is www there is no sub domaine
        };
    }

    /// <summary>
    /// check if a url has a tld type
    /// </summary>
    /// <param name="url"></param>
    /// <param name="tld"></param>
    /// <returns></returns>
    public static bool TldIs(string url, string tld)
        => string.Equals(GetTld(url), tld, StringComparison.OrdinalIgnoreCase);


    /// <summary>
    /// Get the scheme of url
    /// </summary>
    /// <param name="url"></param>
    /// <returns></returns>
    public static string GetScheme(string url)
    {
        string scheme;
        try
        {
            Uri uri = new(url);
            scheme = uri.Scheme;
        }
        catch (InvalidOperationException)
        {
            scheme = "Unknow";
        }
        return scheme;
    }

    public static string[] ExtractAllDomains(string url, bool includeScheme = true)
    {
        if (UrlInfoHelper.IsIP(url))
            return [GetHost(url)];


        List<string> domains = [];

        try
        {
            Uri uri = new (url);
            string host = uri.Host;
            string[] parts = host.Split('.');
            string schemeDomain;

            for (int i = parts.Length - 2; i >= 0; i--)
            {
                if (includeScheme)
                    schemeDomain = $"{uri.Scheme}://{string.Join(".", parts, i, parts.Length - i)}";
                else
                    schemeDomain = string.Join(".", parts, i, parts.Length - i);

                domains.Add(schemeDomain + "/");
            }
        }
        catch (UriFormatException)
        {
            Console.WriteLine("Invalid URL format");
            return [];
        }

        return [.. domains];
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="url"></param>
    /// <returns></returns>
    public static string GetRevHost(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
            return string.Empty;

        string host = uri.Host;
        char[] parts = [.. host];

        Array.Reverse(parts);

        string reversedDomain = string.Join("", parts);
        reversedDomain += ".";

        return reversedDomain;
    }



    public static string ChangeTLD(string url, string newTld)
    {
        //TODO : Add try catch
        Uri uri = new(url);
        return uri.Scheme + "://" + uri.Host.Replace(uri.Host[uri.Host.LastIndexOf('.')..], newTld) + uri.PathAndQuery;
    }


    /// <summary>
    /// Vérifie de manière asynchrone si le host d'une URL existe dans le DNS.
    /// </summary>
    /// <param name="url">L'URL à tester. Doit être une URL absolue (ex : "https://example.com").</param>
    /// <param name="ct">Token permettant d'annuler l'opération.</param>
    /// <returns>
    /// <c>true</c> si le host existe et a été résolu avec succès,  
    /// <c>false</c> si le host n'existe pas ou en cas d'erreur réseau,  
    /// <c>null</c> si l'URL est invalide ou si l'opération a été annulée.
    /// </returns>
    /// <remarks>
    /// Cette méthode utilise <see cref="System.Net.Dns.GetHostAddressesAsync"/> pour vérifier l'existence du host.
    /// Une URL relative ou malformée retourne <c>null</c>.  
    /// L'annulation via <paramref name="ct"/> retourne également <c>null</c>.
    /// </remarks>
    public static async Task<bool?> TryHostExistAsync(string url, CancellationToken ct)
    {
        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) || string.IsNullOrEmpty(uri.Host))
                return null;

            await System.Net.Dns.GetHostAddressesAsync(uri.Host, ct);
            return true;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch
        {
            return false;
        }
    }

    public static async Task<HostExist> AllHttpHostExistAsync(string url, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(url))
            return HostExist.uknow;

        // Lancer les deux tests en parallèle
        var httpTask = TryHostExistAsync(UrlInfoHelper.ToHttp(url), ct);
        var httpsTask = TryHostExistAsync(UrlInfoHelper.ToHttps(url), ct);

        await Task.WhenAll(httpTask, httpsTask);

        bool? httpResult = await httpTask;
        bool? httpsResult = await httpsTask;

        // Si les deux sont null → erreur ou cancellation
        if (httpResult is null && httpsResult is null)
            return HostExist.uknow;

        // Les deux existent
        if (httpResult == true && httpsResult == true)
            return HostExist.all;

        // Seul HTTP existe
        if (httpResult == true)
            return HostExist.http;

        // Seul HTTPS existe
        if (httpsResult == true)
            return HostExist.https;

        // Cas restant : erreur ou host inexistant
        return HostExist.uknow;
    }


    public enum HostExist // FIXME : A sortir et mettre en model
    {
        uknow, //relatif, erreur, annulation, 
        http,
        https,
        all
    }


}
