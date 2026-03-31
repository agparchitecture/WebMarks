using System;
using System.Collections.Generic;
using System.Linq;

namespace WebMarks.Core.Browsers;

public class FfoxBrowser
{

    /// <summary>
    /// Get the firefox profile directory
    /// </summary>
    /// <value>the path of directory</value>
    public static string FFProfileDir => Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + "\\Mozilla\\Firefox\\Profiles\\";

    /// <summary>
    /// Get the file name of firefox bookmarks
    /// </summary>
    /// <value>the default file name</value>
    protected string FFPlaceFileName => "places.sqlite";


    /// <summary>
    /// Get if Firefox is installed
    /// </summary>
    /// <returns>true if firefox is installed else false</returns>
    public bool FFInstalled => System.IO.Directory.Exists(FFProfileDir);

    /// <summary>
    /// Get the number of firefox profile in windows session
    /// </summary>
    /// <value></value>
    public int ProfilesCount => ProfilesDir.Length;


    /// <summary>
    /// Get all profile directory of firefox
    /// </summary>
    /// <value></value>
    public string[] ProfilesDir => System.IO.Directory.GetDirectories(FFProfileDir);


    /// <summary>
    /// Get all existing profile name of firefox
    /// </summary>
    /// <value>array of string with profile name</value>
    public string[] ProfilesName
    {
        get
        {
            List<string> names = [];

            foreach (string profile in ProfilesDir)
                names.Add(profile.Split('\\').Last());

            return names.ToArray();
        }
    }


    /// <summary>
    /// Get if firefox is running
    /// </summary>
    /// <value>true if running else false</value>
    public bool FFIsRunning => System.Diagnostics.Process.GetProcessesByName("firefox").Length > 0;


    public string ProfilFile(string profilName)
    => FFProfileDir + "\\" + profilName + "\\" + FFPlaceFileName;


    /// <summary>
    /// Check if specified firefox profile exist
    /// </summary>
    /// <param name="profileName"></param>
    /// <returns>true if exist else false</returns>
    public bool ProfileExist(string profileName)
    {
        if (string.IsNullOrEmpty(profileName))
            return false;

        return System.IO.Directory.Exists(FFProfileDir + "\\" + profileName);
    }


}


/*









/*chrome et brave ont-ils des profils?
Oui,
Chrome et Brave utilisent tous deux une architecture basée sur Chromium, ce qui signifie qu'ils gèrent les profils de manière quasi identique, mais à des emplacements différents de Firefox.
Contrairement à Firefox qui utilise un dossier Profiles dédié, les navigateurs Chromium stockent le profil par défaut dans un dossier nommé Default, et les profils supplémentaires dans des dossiers nommés Profile 1, Profile 2, etc.
Emplacements des profils par OS
Navigateur	Windows (AppData\Local)	Linux (Home)
Google Chrome	Google\Chrome\User Data\	.config/google-chrome/
Brave	BraveSoftware\Brave-Browser\User Data\	.config/BraveSoftware/Brave-Browser/
Structure interne
À l'intérieur de ces dossiers "User Data", vous trouverez :

    Le dossier Default : contient l'historique, les cookies et les favoris du premier profil.
    Les dossiers Profile X : contiennent les données des autres profils créés par l'utilisateur.
    Le fichier Local State (JSON) : un fichier crucial à la racine du dossier "User Data" qui liste tous les profils existants et leurs noms réels.

Exemple de détection en C# (Multiplateforme)
Voici comment cibler le dossier racine des profils pour Chrome :
csharp

public static string GetChromeUserData()
{
    if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
    {
        // LocalApplicationData correspond à AppData\Local
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), 
            "Google", "Chrome", "User Data");
    }
    else
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), 
            ".config", "google-chrome");
    }
}






comment savoir comment les logiciel ont été installé via synaptic apt-get ou snap?
Pour savoir comment un logiciel a été installé sur Linux (Debian/Ubuntu), il faut interroger les différentes bases de données de paquets. Voici comment distinguer les sources en C# ou via le terminal :
1. Synaptic vs apt-get (Format .deb)
Synaptic n'est qu'une interface graphique pour apt. Que vous utilisiez apt-get, apt ou Synaptic, le logiciel est enregistré dans la même base de données (dpkg).

Comment vérifier : Si la commande dpkg -s <nom> renvoie des informations, il s'agit d'une installation "native" (APT/Synaptic).
En C# : Exécutez dpkg-query -W -f='${Status}' <nom> via Process. Si la sortie contient install ok installed, c'est un paquet APT. 

2. Snap (Format isolant)
Les logiciels Snap sont isolés et stockés dans un répertoire spécifique (/snap). 

Comment vérifier : Utilisez la commande snap list | grep <nom>. Si le nom apparaît, c'est un Snap.
Indice visuel : Le chemin de l'exécutable (which <nom>) commencera par /snap/bin/. 

3. Résumé des commandes de test (utilisables en C#)
Source 	Commande Terminal de test	Chemin typique de l'exécutable
APT / Synaptic	dpkg -l <nom>	/usr/bin/ ou /bin/
Snap	snap list <nom>	/snap/bin/
Flatpak	`flatpak list	grep `
Exemple C# pour identifier la source
Voici un extrait pour tester si un logiciel vient de Snap ou d'APT :
csharp

public string GetInstallationSource(string name)
{
// Test 1: Est-ce un Snap ?
if (RunCommand("snap", $"list {name}")) return "Snap";

// Test 2: Est-ce un APT/Synaptic ?
if (RunCommand("dpkg", $"-s {name}")) return "APT/Synaptic";

return "Inconnu ou non installé";
}

private bool RunCommand(string cmd, string args)
{
try {
    var proc = Process.Start(new ProcessStartInfo(cmd, args) { 
        RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true 
    });
    proc.WaitForExit();
    return proc.ExitCode == 0;
} catch { return false; }
}

Utilisez le code avec précaution.
Note importante : Si vous avez installé un logiciel via un .deb téléchargé sur internet (ex: Google Chrome), il apparaîtra comme APT/Synaptic car il utilise le système dpkg pour s'installer sur le système. 
Souhaitez-vous également détecter les installations Flatpak, qui sont de plus en plus courantes sur Linux ?





*/



