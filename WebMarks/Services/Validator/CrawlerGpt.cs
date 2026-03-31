using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using WebMarks.Models;

namespace WebMarks.Services.Validator;

/*Parfait ! Voici une **classe complète `UrlCrawler`** en C# prête à l’emploi, optimisée pour crawler des milliers d’URL rapidement, avec :

* Singleton `HttpClient`
* HEAD → fallback GET
*Timeout et annulation(`CancellationToken`)
* Gestion des erreurs DNS / HTTP / SSL / timeout
* Parallélisme contrôlé via `SemaphoreSlim`
* Retour d’un objet `UrlCheck` avec code HTTP, redirection, message d’erreur

---

```csharp*/


public class UrlCrawler
{
    // Codes retour spéciaux
    public const int ERROR = -1;
    public const int TIMEOUT = -2;
    public const int SSL_ERROR = -3;

    // HttpClient singleton
    private static readonly HttpClient _httpClient; //FIXME : à disposer...

    static UrlCrawler()
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 10,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            UseCookies = false
        };

        _httpClient = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; UrlCrawler/1.0)");
    }

    // Vérifie une seule URL
    public static async Task<UrlCheck> CheckUrlAsync(string url, CancellationToken ct)
    {
        UrlCheck chk = new();

        try
        {
            ct.ThrowIfCancellationRequested();

            using var headRequest = new HttpRequestMessage(HttpMethod.Head, url);
            using var response = await _httpClient.SendAsync(headRequest, HttpCompletionOption.ResponseHeadersRead, ct); //FIXME: Timeout = Exception voir pour relmancer avec get?

            //FIXME : Attention si erreur sur headRequest par time out de response pas de suite.... à corriger pour tenter un get

            if (response.IsSuccessStatusCode)
            {
                var finalUrl = response.RequestMessage?.RequestUri?.AbsoluteUri?.ToString() ?? "";

                if (finalUrl != (url + "/") && finalUrl != url) //TODO : vérifier si redirection de http vers https uniquement.
                    chk.UrlRedirection = finalUrl;

                chk.HostState = HostExist.Valid;
                chk.ReturnCode = (int)response.StatusCode;
                chk.State = CheckState.Finish;

                return chk;
            }
            
            ct.ThrowIfCancellationRequested();

            // fallback GET si HEAD non supporté
            if (response.StatusCode == HttpStatusCode.MethodNotAllowed ||
                response.StatusCode == HttpStatusCode.NotImplemented)
            {
                ct.ThrowIfCancellationRequested();
                using var getRequest = new HttpRequestMessage(HttpMethod.Get, url);
                using var getResponse = await _httpClient.SendAsync(getRequest, HttpCompletionOption.ResponseHeadersRead, ct);
                chk.ReturnCode = (int)getResponse.StatusCode;
                chk.UrlRedirection = getResponse.RequestMessage?.RequestUri?.ToString() ?? "";
            }
            else
            {
                ct.ThrowIfCancellationRequested();
                chk.ReturnCode = (int)response.StatusCode;
                chk.UrlRedirection = response.RequestMessage?.RequestUri?.ToString() ?? "";
            }

            chk.State = CheckState.Finish;
            return chk;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }// annulation propagée
        catch (TaskCanceledException) { return UrlCheck.BuildOnTimeOut(); }
        catch (HttpRequestException ex) { return HandleHttpRequestException(ex); }
        catch (System.Security.Authentication.AuthenticationException ex) { return UrlCheck.BuildOnSslError(ex.Message); }
        catch (Exception ex) { return UrlCheck.BuildOnError(ex.Message); }

    }




    private static UrlCheck HandleHttpRequestException(HttpRequestException ex)
    {
        UrlCheck chk = UrlCheck.BuildOnErrorHost();

        if (ex.InnerException is System.Net.Sockets.SocketException socket)
        {
            switch (socket.SocketErrorCode)
            {
                case System.Net.Sockets.SocketError.HostNotFound:
                    chk.HostState = HostExist.NotFound;
                    chk.ErrorMessage = "Host not found";
                    break;
                case System.Net.Sockets.SocketError.ConnectionRefused:
                    chk.HostState = HostExist.ConnectionRefused;
                    chk.ErrorMessage = "Connection refused";
                    break;
                case System.Net.Sockets.SocketError.TimedOut:
                    chk.HostState = HostExist.Timeout;
                    chk.ErrorMessage = "Connection timeout";
                    break;
            }
        }
        return chk;
    }




    // Crawler de plusieurs URLs avec parallélisme limité
    public static async Task<Dictionary<string, UrlCheck>> CrawlUrlsAsync(IEnumerable<string> urls, int maxParallel, CancellationToken ct)
    {
        var results = new Dictionary<string, UrlCheck>();
        var semaphore = new SemaphoreSlim(maxParallel);

        var tasks = urls.Select(async url =>
        {
            await semaphore.WaitAsync(ct);
            try
            {
                var chk = await CheckUrlAsync(url, ct);
                lock (results)
                {
                    results[url] = chk;
                }
            }
            finally
            {
                semaphore.Release();
            }
        });

        await Task.WhenAll(tasks);

        return results;
    }
}

/*
```

---

### ✅ Utilisation simple

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));

var urls = new[]
{
    "https://example.com",
    "https://nonexistent.domain",
    "https://expired.badssl.com"
};

// Crawl avec 50 requêtes simultanées max
var results = await UrlCrawler.CrawlUrlsAsync(urls, 50, cts.Token);

foreach (var kvp in results)
{
    Console.WriteLine($"{kvp.Key} -> Code: {kvp.Value.ReturnCode}, Redirect: {kvp.Value.UrlRedirection}, Error: {kvp.Value.ErrorMessage}");
}
```

---

### ⚡ Points forts

1. * *Parallélisme contrôlé * * → pas de surcharge réseau / sockets
2. **HEAD + fallback GET** → rapide et fiable
3. **Timeout et annulation** → tu peux arrêter tout le crawler
4. **Gestion complète des erreurs** → DNS, SSL, HTTP, timeout
5. **HttpClient singleton** → évite épuisement des sockets

---

Si tu veux, je peux te montrer **une version encore plus rapide**, capable de **crawling asynchrone massif** avec `Parallel.ForEachAsync` et `SocketsHttpHandler` pour atteindre 5000+ requêtes/s.

Veux‑tu que je fasse ça ?
*/