using System;
using System.Data;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using WebMarks.Core.UrlHelpers;
using WebMarks.Models;

namespace WebMarks.Services.Validator;


public class Crawler
{
    //TODO : Evo
    // prévoir des optiosn pour le crawler time out, type de browser, option de gestion des vérification (type de fonction pour le host, ...)

    private static readonly HttpClient _httpClient = new(new HttpClientHandler()
    {
        AllowAutoRedirect = true,
        MaxAutomaticRedirections = 10,
        AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate,
        UseCookies = false // désactiver cookies pour accélérer les milliers de requêtes
    })
    {
        Timeout = TimeSpan.FromSeconds(20),
        //DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; MyCrawler/1.0)")
        //DefaultRequestHeaders.UserAgent.ParseAdd(
        //    "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:111.0) Gecko/20100101 Firefox/111.0"
        //);
    };

    public Crawler()
    {
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; MyCrawler/1.0)");
    }

    




    internal async Task<UrlCheck> CheckUrlAdvancedAsync(UrlBase url, CancellationToken ct) //FIXME : à mettre depuis une string et non urlBase
    {
        UrlCheck result = url.Check ??= new() { State = CheckState.Started };




        var currentUrl = url.Url;
        result.State = CheckState.InProgress;

        //TODO : Voir si Spécific... avant de traiter...

        DomaineInfoHelper.HostExist exist = //FIXMe : hostinfo avec plusieurs sources.
            await DomaineInfoHelper.AllHttpHostExistAsync(currentUrl, ct);

        if (exist == DomaineInfoHelper.HostExist.uknow)
            return new(); //FIXME : { HostValid = false }

        if (!url.IsHttps && await IsHttpsRedirectionAsync(currentUrl, ct))
            return new();



        //On vérifie le reste
        url.Check = await CheckUrlAsync_bis(url.Url, ct);
        url.Check.State = CheckState.Finish;

        return url.Check;

        /*for (int i = 0; i < 10; i++) //10 redirection max...
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, currentUrl);
            using var response = await _httpClient.SendAsync(request, ct);

            // 1️⃣ HTTP redirects
            if ((int)response.StatusCode >= 300 && (int)response.StatusCode < 400)
            {
                var location = response.Headers.Location;

                if (location == null)
                    break;

                if (!location.IsAbsoluteUri)
                    location = new Uri(new Uri(currentUrl), location);

                currentUrl = location.ToString();
                result.RedirectChain.Add(currentUrl);
                continue;
            }

            var html = await response.Content.ReadAsStringAsync(ct);

            // 2️⃣ meta refresh
            var metaMatch = Regex.Match(
                html,
                @"<meta[^>]*http-equiv\s*=\s*[""']refresh[""'][^>]*url=([^""']+)",
                RegexOptions.IgnoreCase);

            if (metaMatch.Success)
            {
                var metaUrl = metaMatch.Groups[1].Value.Trim();
                var uri = new Uri(new Uri(currentUrl), metaUrl);

                currentUrl = uri.ToString();
                result.RedirectChain.Add(currentUrl);
                continue;
            }

            // 3️⃣ JS redirect
            var jsMatch = Regex.Match(
                html,
                @"(window\.location|location\.href)\s*=\s*[""']([^""']+)[""']",
                RegexOptions.IgnoreCase);

            if (jsMatch.Success)
            {
                var jsUrl = jsMatch.Groups[2].Value.Trim();
                var uri = new Uri(new Uri(currentUrl), jsUrl);

                currentUrl = uri.ToString();
                result.RedirectChain.Add(currentUrl);
                continue;
            }

            // 4️⃣ canonical
            var canonicalMatch = Regex.Match(
                html,
                @"<link[^>]*rel\s*=\s*[""']canonical[""'][^>]*href\s*=\s*[""']([^""']+)[""']",
                RegexOptions.IgnoreCase);

            if (canonicalMatch.Success)
            {
                var canonicalUrl = canonicalMatch.Groups[1].Value.Trim();
                var uri = new Uri(new Uri(currentUrl), canonicalUrl);

                if (uri.ToString() != currentUrl)
                {
                    currentUrl = uri.ToString();
                    result.RedirectChain.Add(currentUrl);
                    continue;
                }
            }

            break;
        }

        stopwatch.Stop();

        result = result.WithFinalUrl(currentUrl).WithTotalTime(stopwatch.Elapsed);

        return new();*/

    }

    public static async Task<UrlCheck> CheckUrlAsync(string url, CancellationToken ct)
    {
        UrlCheck chk = new();

        try
        {
            using HttpResponseMessage response = await _httpClient.GetAsync(url, ct);

            chk.ReturnCode = (int)response.StatusCode;

            string responseUri = response.RequestMessage?.RequestUri?.ToString() ?? "";

            if (!string.Equals(responseUri, url, StringComparison.OrdinalIgnoreCase))
                chk.UrlRedirection = responseUri;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            Console.WriteLine("Annulation demandée par l'appelant");
            throw;
        }
        catch (HttpRequestException ex)
        {
            chk.ReturnCode = UrlCheck.ERROR;
            chk.ErrorMessage = ex.Message;
        }
        catch (Exception ex)
        {
            chk.ReturnCode = UrlCheck.ERROR;
            chk.ErrorMessage = ex.Message;
        }

        return chk;
    }





    public static async Task<UrlCheck> CheckUrlAsync_bis(string url, CancellationToken ct)
    {
        UrlCheck chk = new();

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Head, url);

            using HttpResponseMessage response =
                await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);

            chk.ReturnCode = (int)response.StatusCode;

            string finalUrl = response.RequestMessage?.RequestUri?.ToString() ?? "";

            if (!string.Equals(finalUrl, url, StringComparison.OrdinalIgnoreCase))
                chk.UrlRedirection = finalUrl;

            return chk;
        }

        // Annulation externe
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }

        // Timeout HttpClient
        catch (TaskCanceledException)
        {
            chk.ReturnCode = -1000;  //TODO : UrlCheck.TIMEOUT;
            chk.ErrorMessage = "Timeout";
        }

        // Erreurs réseau (DNS, host unreachable, etc.)
        catch (HttpRequestException ex)
        {
            chk.ReturnCode = UrlCheck.ERROR;
            chk.ErrorMessage = ex.Message;

            if (ex.InnerException is System.Net.Sockets.SocketException socket)
            {
                switch (socket.SocketErrorCode)
                {
                    case System.Net.Sockets.SocketError.HostNotFound:
                        chk.ErrorMessage = "Host not found";
                        //FIXME : placer une erreur -1
                        break;

                    case System.Net.Sockets.SocketError.ConnectionRefused:
                        chk.ErrorMessage = "Connection refused";
                        break;

                    case System.Net.Sockets.SocketError.TimedOut:
                        chk.ErrorMessage = "Connection timeout";
                        break;
                }
            }
        }

        // SSL error
        catch (System.Security.Authentication.AuthenticationException ex)
        {
            chk.ReturnCode = -2000;  //TODO : UrlCheck.SSL_ERROR;
            chk.ErrorMessage = ex.Message;
        }

        catch (Exception ex)
        {
            chk.ReturnCode = UrlCheck.ERROR;
            chk.ErrorMessage = ex.Message;
        }

        return chk;
    }








    private async Task<bool> IsHttpsRedirectionAsync(string url, CancellationToken ct)
    {
        if (url.StartsWith("https://") || UrlInfoHelper.IsSpecificUrl(url, out _)) return false;

        if (url.StartsWith("Http://"))
            url = "https://" + url[7..];

        try
        {
            using var httpsRequest = new HttpRequestMessage(HttpMethod.Head, url);
            using var httpsResponse = await _httpClient.SendAsync(httpsRequest, ct);

            return httpsResponse.IsSuccessStatusCode;
        }
        catch { return false; }
    }

























    internal async Task<UrlResolutionResult> ResolveUrlAdvancedAsync(UrlBase url, CancellationToken ct)
    {

        var result = new UrlResolutionResult();
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        var currentUrl = url.Url;










        //if(HostHelpers.HostExistAsync(url, ct))


        //if (!currentUrl.StartsWith("https://"))
        //    currentUrl = GetHttpsRedir(currentUrl);

        // tentative upgrade HTTPS
        if (currentUrl.StartsWith("http://"))
        {
            var httpsAttempt = "https://" + currentUrl.Substring(7); //TODO : string to replace

            try
            {
                using var httpsRequest = new HttpRequestMessage(HttpMethod.Head, httpsAttempt);
                using var httpsResponse = await _httpClient.SendAsync(httpsRequest, ct);

                if (httpsResponse.IsSuccessStatusCode)
                {
                    result = result.WithHttpsUpgrade(true);
                    currentUrl = httpsAttempt;
                    result.RedirectChain.Add(currentUrl);
                }

            }
            catch { }
        }






        for (int i = 0; i < 10; i++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, currentUrl);
            using var response = await _httpClient.SendAsync(request, ct);

            // 1️⃣ HTTP redirects
            if ((int)response.StatusCode >= 300 && (int)response.StatusCode < 400)
            {
                var location = response.Headers.Location;

                if (location == null)
                    break;

                if (!location.IsAbsoluteUri)
                    location = new Uri(new Uri(currentUrl), location);

                currentUrl = location.ToString();
                result.RedirectChain.Add(currentUrl);
                continue;
            }

            var html = await response.Content.ReadAsStringAsync(ct);

            // 2️⃣ meta refresh
            var metaMatch = Regex.Match(
                html,
                @"<meta[^>]*http-equiv\s*=\s*[""']refresh[""'][^>]*url=([^""']+)",
                RegexOptions.IgnoreCase);

            if (metaMatch.Success)
            {
                var metaUrl = metaMatch.Groups[1].Value.Trim();
                var uri = new Uri(new Uri(currentUrl), metaUrl);

                currentUrl = uri.ToString();
                result.RedirectChain.Add(currentUrl);
                continue;
            }

            // 3️⃣ JS redirect
            var jsMatch = Regex.Match(
                html,
                @"(window\.location|location\.href)\s*=\s*[""']([^""']+)[""']",
                RegexOptions.IgnoreCase);

            if (jsMatch.Success)
            {
                var jsUrl = jsMatch.Groups[2].Value.Trim();
                var uri = new Uri(new Uri(currentUrl), jsUrl);

                currentUrl = uri.ToString();
                result.RedirectChain.Add(currentUrl);
                continue;
            }

            // 4️⃣ canonical
            var canonicalMatch = Regex.Match(
                html,
                @"<link[^>]*rel\s*=\s*[""']canonical[""'][^>]*href\s*=\s*[""']([^""']+)[""']",
                RegexOptions.IgnoreCase);

            if (canonicalMatch.Success)
            {
                var canonicalUrl = canonicalMatch.Groups[1].Value.Trim();
                var uri = new Uri(new Uri(currentUrl), canonicalUrl);

                if (uri.ToString() != currentUrl)
                {
                    currentUrl = uri.ToString();
                    result.RedirectChain.Add(currentUrl);
                    continue;
                }
            }

            break;
        }

        stopwatch.Stop();

        result = result.WithFinalUrl(currentUrl).WithTotalTime(stopwatch.Elapsed);

        return new();






    }














































    public async Task<UrlResolutionResult> ResolveUrlAdvancedAsync(string url, CancellationToken ct)
    {
        var result = new UrlResolutionResult();
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        var currentUrl = url;


        //if(HostHelpers.HostExistAsync(url, ct))


        //if (!currentUrl.StartsWith("https://"))
        //    currentUrl = GetHttpsRedir(currentUrl);

        // tentative upgrade HTTPS
        if (currentUrl.StartsWith("http://"))
        {
            var httpsAttempt = "https://" + currentUrl.Substring(7); //TODO : string to replace

            try
            {
                using var httpsRequest = new HttpRequestMessage(HttpMethod.Head, httpsAttempt);
                using var httpsResponse = await _httpClient.SendAsync(httpsRequest, ct);

                if (httpsResponse.IsSuccessStatusCode)
                {
                    result = result.WithHttpsUpgrade(true);
                    currentUrl = httpsAttempt;
                    result.RedirectChain.Add(currentUrl);
                }

            }
            catch { }
        }






        for (int i = 0; i < 10; i++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, currentUrl);
            using var response = await _httpClient.SendAsync(request, ct);

            // 1️⃣ HTTP redirects
            if ((int)response.StatusCode >= 300 && (int)response.StatusCode < 400)
            {
                var location = response.Headers.Location;

                if (location == null)
                    break;

                if (!location.IsAbsoluteUri)
                    location = new Uri(new Uri(currentUrl), location);

                currentUrl = location.ToString();
                result.RedirectChain.Add(currentUrl);
                continue;
            }

            var html = await response.Content.ReadAsStringAsync(ct);

            // 2️⃣ meta refresh
            var metaMatch = Regex.Match(
                html,
                @"<meta[^>]*http-equiv\s*=\s*[""']refresh[""'][^>]*url=([^""']+)",
                RegexOptions.IgnoreCase);

            if (metaMatch.Success)
            {
                var metaUrl = metaMatch.Groups[1].Value.Trim();
                var uri = new Uri(new Uri(currentUrl), metaUrl);

                currentUrl = uri.ToString();
                result.RedirectChain.Add(currentUrl);
                continue;
            }

            // 3️⃣ JS redirect
            var jsMatch = Regex.Match(
                html,
                @"(window\.location|location\.href)\s*=\s*[""']([^""']+)[""']",
                RegexOptions.IgnoreCase);

            if (jsMatch.Success)
            {
                var jsUrl = jsMatch.Groups[2].Value.Trim();
                var uri = new Uri(new Uri(currentUrl), jsUrl);

                currentUrl = uri.ToString();
                result.RedirectChain.Add(currentUrl);
                continue;
            }

            // 4️⃣ canonical
            var canonicalMatch = Regex.Match(
                html,
                @"<link[^>]*rel\s*=\s*[""']canonical[""'][^>]*href\s*=\s*[""']([^""']+)[""']",
                RegexOptions.IgnoreCase);

            if (canonicalMatch.Success)
            {
                var canonicalUrl = canonicalMatch.Groups[1].Value.Trim();
                var uri = new Uri(new Uri(currentUrl), canonicalUrl);

                if (uri.ToString() != currentUrl)
                {
                    currentUrl = uri.ToString();
                    result.RedirectChain.Add(currentUrl);
                    continue;
                }
            }

            break;
        }

        stopwatch.Stop();

        result = result.WithFinalUrl(currentUrl).WithTotalTime(stopwatch.Elapsed);

        return result;
    }




    /*public async UrlResolutionResult GetHttpsRedir(string url, CancellationToken ct)
    {
        string currentUrl = url;
        UrlResolutionResult result;

        // tentative upgrade HTTPS
        if (url.StartsWith("http://"))
        {
            var httpsAttempt = "https://" + url[7..];

            try
            {
                using var httpsRequest = new HttpRequestMessage(HttpMethod.Head, httpsAttempt);
                using var httpsResponse = await _httpClient.SendAsync(httpsRequest, ct);

                if (httpsResponse.IsSuccessStatusCode)
                {
                    result = result.WithHttpsUpgrade(true);
                    currentUrl = httpsAttempt;
                    result.RedirectChain.Add(currentUrl);
                }

                return result;
            }
            catch { }
        }
    }*/
}
















