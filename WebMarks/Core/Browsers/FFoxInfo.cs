using System;
using System.IO;
using System.Linq;

namespace WebMarks.Services.Managers.FFox;


using System.Diagnostics;

public class FFoxInfo
{
    /// <summary>
    /// Obtient le chemin racine des profils Firefox selon le système d'exploitation.
    /// </summary>
    /// <value>Le chemin complet du répertoire parent des profils.</value>
    public static string FFProfileDir
    {
        get
        {
            // EVO : Gérer les chemins spécifiques pour les installations Snap et Flatpak sur Linux.
            if (OperatingSystem.IsWindows())
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mozilla", "Firefox", "Profiles");

            if (OperatingSystem.IsMacOS())
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "Firefox", "Profiles");

            // Linux (installation classique via gestionnaire de paquets .deb/.rpm)
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".mozilla", "firefox");
        }
    }

    /// <summary>
    /// Obtient le nom du fichier de base de données des marque-pages et de l'historique.
    /// </summary>
    protected static string FFPlaceFileName => "places.sqlite";

    /// <summary>
    /// Vérifie si le répertoire de configuration de Firefox existe sur le système.
    /// </summary>
    /// <returns>True si le répertoire est trouvé, sinon False.</returns>
    public static bool FfInstalled => Directory.Exists(FFProfileDir);

    /// <summary>
    /// Obtient le nombre de profils Firefox détectés.
    /// </summary>
    public int ProfilesCount => ProfilesDir.Length;

    /// <summary>
    /// Liste tous les répertoires de profils trouvés dans le dossier racine.
    /// </summary>
    public string[] ProfilesDir => Directory.Exists(FFProfileDir) 
        ? Directory.GetDirectories(FFProfileDir) 
        : Array.Empty<string>();

    /// <summary>
    /// Liste les noms de tous les profils existants.
    /// </summary>
    /// <value>Un tableau de chaînes contenant uniquement les noms des dossiers de profils.</value>
    public string[] ProfilesName => ProfilesDir
        .Select(path => new DirectoryInfo(path).Name)
        .ToArray();

    /// <summary>
    /// Indique si une instance de Firefox est actuellement en cours d'exécution.
    /// </summary>
    public bool FFIsRunning => Process.GetProcessesByName("firefox").Length > 0;

    /// <summary>
    /// Construit le chemin complet vers le fichier de données pour un profil spécifique.
    /// </summary>
    /// <param name="profilName">Le nom du dossier du profil.</param>
    /// <returns>Le chemin complet vers le fichier sqlite.</returns>
    public static string ProfilFile(string profilName)
        => Path.Combine(FFProfileDir, profilName, FFPlaceFileName);

    /// <summary>
    /// Vérifie l'existence physique du fichier de données pour un profil donné.
    /// </summary>
    /// <param name="profilName">Le nom du profil à tester.</param>
    /// <returns>Le chemin complet si le fichier existe, sinon une chaîne vide.</returns>
    public string CreateProfilFile(string profilName)
    {
        string file = ProfilFile(profilName);
        return File.Exists(file) ? file : string.Empty;
    }

    /// <summary>
    /// Vérifie si un profil spécifique existe dans le répertoire des profils.
    /// </summary>
    /// <param name="profileName">Le nom du profil à rechercher.</param>
    /// <returns>True si le dossier du profil existe.</returns>
    public bool ProfileExist(string profileName)
    {
        if (string.IsNullOrEmpty(profileName)) return false;
        return Directory.Exists(Path.Combine(FFProfileDir, profileName));
    }
}


/*public class FFoxInfo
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
    protected static string FFPlaceFileName => "places.sqlite";


    /// <summary>
    /// Get if Firefox is installed
    /// </summary>
    /// <returns>true if firefox is installed else false</returns>
    public static bool FfInstalled => Directory.Exists(FFProfileDir);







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
            List<string> names = new List<string>();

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


    public static string ProfilFile(string profilName)
        => Path.Combine(FFProfileDir, profilName, FFPlaceFileName);


    /// <summary>
    /// Create the full path of a specified profile name
    /// </summary>
    /// <param name="profilName">profil name</param>
    /// <returns>full path of a profil else return a empty string</returns>
    public string CreateProfilFile(string profilName)
    {
        string file = FFProfileDir + profilName + "\\" + FFPlaceFileName;

        if (!System.IO.File.Exists(file))
            file = string.Empty;

        return file;
    }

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
}*/