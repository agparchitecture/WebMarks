using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;



//#if WINDOWS_BUILD// On ne déclare le namespace que si on est sur Windows
using Microsoft.Win32;

using WebMarks.Services.Managers.FFox;
//#endif


namespace WebMarks.Core.Utils;


internal enum WebBrowserEnum
{
    Undefined,
    //Applications
    FireFox,
    Chrome,
    Brave,
    Edge,
    //Fichiers
    PlaceSqlite,
    HtmlBookmarks
}


internal class BrowserDetector
{
    public BrowserDetector()
    { }

    public WebBrowserEnum[] GetInstalledBrowser()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return GetInstalledOnWindows();
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            return GetInstalledOnLinux();

        return [];
    }

    internal string[] GetProfils(WebBrowserEnum browser)
    {
        if (browser == WebBrowserEnum.FireFox)
            return GetfirefoxProfils();

        return [];
    }

    private string[] GetfirefoxProfils()
    {
        FFoxInfo t = new();
        string[] profils = t.ProfilesName;

        return profils;
    }












    // --- WINDOWS

    private WebBrowserEnum[] GetInstalledOnWindows()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            throw new PlatformNotSupportedException("Cette fonction nécessite Windows.");

        //FIXME : se passer du registre pour permettre une compile unique
        //#if WINDOWS_BUILD
        List<WebBrowserEnum> installed = [];

        // Note : On retire "HKEY_LOCAL_MACHINE\" car on part déjà de Registry.LocalMachine
        var registryPaths = new Dictionary<WebBrowserEnum, string[]>
            {
                { WebBrowserEnum.FireFox, new[] { @"SOFTWARE\Mozilla\Firefox", @"SOFTWARE\WOW6432Node\Mozilla\Firefox" } },
                { WebBrowserEnum.Brave,   new[] { @"SOFTWARE\BraveSoftware\Brave", @"SOFTWARE\WOW6432Node\BraveSoftware\Brave" } },
                { WebBrowserEnum.Chrome,  new[] { @"SOFTWARE\Google\Chrome", @"SOFTWARE\WOW6432Node\Google\Chrome" } }
            };

        foreach (var entry in registryPaths)
        {
            foreach (var path in entry.Value)
            {
                // Vérification dans HKLM (Installation système)
                using var hklmKey = Registry.LocalMachine.OpenSubKey(path);
                // Vérification dans HKCU (Installation utilisateur)
                using var hkcuKey = Registry.CurrentUser.OpenSubKey(path);

                if (hklmKey != null || hkcuKey != null)
                {
                    installed.Add(entry.Key);
                    break; // Trouvé, on passe au navigateur suivant
                }
            }
        }

        return [.. installed];

        //#endif
        //return []; 
    }



    // --- LINUX

    private WebBrowserEnum[] GetInstalledOnLinux()
    {
        throw new NotImplementedException();
    }
















    public static bool IsInstalled(string browserName)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return CheckWindows(browserName);
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            return CheckLinux(browserName);
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            return CheckMacOS(browserName);

        return false;
    }

    private static bool CheckWindows(string browserName)
    {


        // On utilise l'API Windows uniquement si on compile pour Windows ou si on est sur Windows
        // Pour éviter toute erreur de type au runtime sur Linux :
#if Windows
        try {
            string[] registryPaths = {
/*                Ordinateur\HKEY_LOCAL_MACHINE\SOFTWARE\Mozilla\Firefox
                Ordinateur\HKEY_LOCAL_MACHINE\SOFTWARE\BraveSoftware\Brave
                Ordinateur\HKEY_LOCAL_MACHINE\SOFTWARE\Google\Chrome*/
                @"SOFTWARE\Clients\StartMenuInternet",
                @"SOFTWARE\WOW6432Node\Clients\StartMenuInternet"
            };

            foreach (var path in registryPaths)
            {
                using var key = Registry.LocalMachine.OpenSubKey(path);
                if (key == null) continue;
                foreach (var sub in key.GetSubKeyNames())
                    if (sub.Contains(browserName, StringComparison.OrdinalIgnoreCase)) return true;
            }
        } catch { }
#endif

        // Alternative simple hors registre pour Windows si le registre échoue
        return false;
    }

    private static bool CheckLinux(string browserName)
    {
        // Mapping des commandes Linux
        string cmd = browserName.ToLower() switch
        {
            "firefox" => "firefox",
            "chrome" => "google-chrome",
            "brave" => "brave-browser",
            "edge" => "microsoft-edge",
            _ => browserName.ToLower()
        };

        // 1. Test classique (PATH) via 'which'
        if (RunCommand("which", cmd)) return true;

        // 2. Test Snap
        if (File.Exists($"/snap/bin/{cmd}")) return true;

        // 3. Test Flatpak (via ID connu)
        string flatpakId = cmd switch
        {
            "firefox" => "org.mozilla.firefox",
            "google-chrome" => "com.google.Chrome",
            "brave-browser" => "com.brave.Browser",
            "microsoft-edge" => "com.microsoft.Edge",
            _ => ""
        };
        if (!string.IsNullOrEmpty(flatpakId) && RunCommand("flatpak", $"info {flatpakId}")) return true;

        return false;
    }

    private static bool CheckMacOS(string browserName)
{
    // On mappe le nom courant vers le nom du bundle .app sur macOS
    string appName = browserName.ToLower() switch
    {
        "chrome" => "Google Chrome.app",
        "firefox" => "Firefox.app",
        "safari" => "Safari.app",
        "edge" => "Microsoft Edge.app",
        "brave" => "Brave Browser.app",
        "opera" => "Opera.app",
        _ => browserName.EndsWith(".app") ? browserName : $"{browserName}.app"
    };

    // Chemins standards des applications sur macOS
    string[] searchPaths = {
        $"/Applications/{appName}",
        $"{Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)}/Applications/{appName}"
    };

    foreach (var path in searchPaths)
    {
        if (Directory.Exists(path))
            return true;
    }

    return false;
}

    private static bool RunCommand(string cmd, string args)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = cmd,
                Arguments = args,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            process?.WaitForExit();
            return process?.ExitCode == 0;
        }
        catch { return false; }
    }


}



/*comment savoir si un logiciel est installé sur linux ou windows avec C#
La méthode pour détecter un logiciel dépend de la plateforme, car
Windows utilise une base de registre centralisée, alors que Linux s'appuie sur des gestionnaires de paquets ou des exécutables dans le PATH.
1. Sur Windows
La méthode la plus fiable consiste à interroger le Registre Windows à l'aide de la bibliothèque Microsoft.Win32. Vous pouvez parcourir les clés de désinstallation pour trouver le nom d'affichage du logiciel. 

    Clés à vérifier : SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall (en 32-bit et 64-bit).
    Alternative : Utiliser WMI (Windows Management Instrumentation) avec la requête SELECT * FROM Win32_Product, bien que cela soit souvent plus lent. 

2. Sur Linux
Il n'existe pas de registre central unique. La détection se fait généralement par deux approches :

    Vérifier la commande : Utiliser la classe Process pour exécuter une commande comme which <nom_logiciel> ou command -v <nom_logiciel>. Si elle renvoie un chemin, le logiciel est accessible.
    Interroger le gestionnaire de paquets : Exécuter une commande spécifique à la distribution via Process :
        Debian/Ubuntu : dpkg -l | grep <nom>.
        RHEL/CentOS : rpm -qa | grep <nom>. 

3. Approche Multiplateforme (C#)
Pour gérer les deux cas dans un même code, utilisez la propriété RuntimeInformation.IsOSPlatform : 
csharp

using System.Runtime.InteropServices;
using System.Diagnostics;

if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) {
    // Logique Registre (Registry.LocalMachine...)
} 
else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux)) {
    // Logique Shell (Process.Start("which", "..."))
}

Utilisez le code avec précaution.
Souhaitez-vous un exemple de code complet pour l'une de ces méthodes spécifiques (Registre Windows ou commande Linux) ?
Les réponses de l'IA peuvent contenir des erreurs. En savoir plus

    [C#] Getting a list of installed software on a PC. - Reddit
    26 févr. 2013 — using System; using Microsoft.Win32; namespace ConsoleApplication1 { class Program { static void Main(string[] args) { string keyN...
    Reddit
    How to check if a software is installed or not in C#? - Stack ...
    1 déc. 2011 — public static bool IsApplictionInstalled(string p_name) { string displayName; RegistryKey key; // search in: CurrentUser key = Reg...
    Stack Overflow
    How can I find out if a specific program is installed? - Ask Ubuntu
    13 déc. 2011 — But assuming the owner is sane - packages should be good enough for most people. Copy link CC BY-SA 3.0. edited Jun 12, 2020 at 14...
    Ask Ubuntu

Tout afficher
oui pour les deux
Voici comment implémenter ces deux méthodes en C# pour détecter la présence d'un logiciel.
1. Sur Windows (Registre)
La méthode la plus robuste consiste à parcourir les clés de désinstallation dans le Registre Windows. Cela permet de trouver les logiciels installés même s'ils ne sont pas dans le PATH.
csharp

using Microsoft.Win32;

public bool IsWindowsSoftwareInstalled(string softwareName)
{
    // Chemins classiques des logiciels installés (64-bit et 32-bit)
    string[] registryPaths = {
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
        @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
    };

    foreach (var path in registryPaths)
    {
        using (RegistryKey key = Registry.LocalMachine.OpenSubKey(path))
        {
            if (key == null) continue;

            foreach (string subkeyName in key.GetSubKeyNames())
            {
                using (RegistryKey subkey = key.OpenSubKey(subkeyName))
                {
                    // On cherche une correspondance dans le nom d'affichage
                    var displayName = subkey.GetValue("DisplayName")?.ToString();
                    if (displayName != null && displayName.Contains(softwareName, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
        }
    }
    return false;
}

Utilisez le code avec précaution.
Note : Utilisez le Package NuGet Microsoft.Win32.Registry si vous êtes sur .NET Core/.NET 5+. 
2. Sur Linux (Commande which)
Sur Linux, on vérifie généralement si l'exécutable est disponible dans le système via la commande which. C'est la méthode standard pour savoir si un outil est prêt à l'emploi. 
csharp

using System.Diagnostics;

public bool IsLinuxSoftwareInstalled(string commandName)
{
    try
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "which",
            Arguments = commandName,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using (var process = Process.Start(startInfo))
        {
            process.WaitForExit();
            // Si 'which' trouve le logiciel, il retourne le code de sortie 0
            return process.ExitCode == 0;
        }
    }
    catch
    {
        return false;
    }
}

Utilisez le code avec précaution.
Synthèse Multiplateforme
Vous pouvez combiner ces deux approches dans une seule fonction :
csharp

public bool IsInstalled(string name)
{
    if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        return IsWindowsSoftwareInstalled(name);
    
    if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        return IsLinuxSoftwareInstalled(name);

    return false;
}

Utilisez le code avec précaution.
Voulez-vous également savoir comment récupérer le chemin d'installation exact ou la version du logiciel une fois détecté ?*/