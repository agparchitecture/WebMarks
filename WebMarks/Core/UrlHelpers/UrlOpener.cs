using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using WebMarks.Models;


namespace WebMarks.Core.UrlHelpers;

public static class UrlOpener
{
    // EVO :
    // Permettre le choix du navigateur et/ou de celui dont le fichier est ouvert en option.
    // Mettere sémaphore en paramètre

    private static readonly SemaphoreSlim _semaphore = new(5); // max 5 tâches à la fois

    public static void Open(IEnumerable<UrlBase> urls)
    {
        foreach (var url in urls)
            _ = OpenUrlAsync(url); //fire-and-forget
    }

    public static void Open(string url)
        => _ = OpenUrlAsync(new Mark(url));


    public static async Task OpenUrlAsync(UrlBase url)
    {

        await _semaphore.WaitAsync(); // attend si trop de tâches en cours

        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                Process.Start(new ProcessStartInfo(url.Url) { UseShellExecute = true });
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                Process.Start("xdg-open", url.Url);
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                Process.Start("open", url.Url);
        }
        catch { } //TODO : logger les erreurs?
        finally
        {
            _semaphore.Release(); // libère pour la prochaine tâche
        }

    }

}
