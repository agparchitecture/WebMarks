using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using WebMarks.Core.SQLite;
using WebMarks.Models;
using WebMarks.Services.Managers.FFox;

namespace WebMarks.Services.MarksManagers.FFox.Connectors;


public class FolderConnector(FFoxDb database) : BaseConnector(database), IFoldersConnector
{
    // --- GENERAL

    /// <summary>
    /// Get all directory without count in firefox bookmarks database
    /// </summary>
    /// <returns>List dossier ordered by parent</returns>
    public List<Folder> GetAllDirectories()
    {
        SqliteReadResult result = FFBdd.Read(FfoxQuery.GetAllDirectory);
        return result.Result is null ? [] : ToFolderList(result.Result);
    }

    /// <summary>
    /// Get all directory with count in firefox bookmarks database
    /// </summary>
    /// <returns>List dossier ordered by parent</returns>
    public List<Folder> GetDirectoriesWithCount() //FIXME : set to async
    {
        SqliteReadResult result = FFBdd.Read(FfoxQuery.GetAllDirectory);

        List<Folder> folders = result.Result is null ? [] : ToFolderList(result.Result);

        System.Threading.Tasks.Parallel.ForEach(folders, folder =>
             {
                 folder.NbMarks = NbMarkInFolder(folder);
                 folder.NbDirectory = NbDirIn(folder);
             });

        /*2. Le piège du Parallel.ForEach (Accès DB)
Dans GetDirectoriesWithCount, tu lances des requêtes en parallèle sur SQLite.
Attention : SQLite (surtout le fichier de Firefox) n'aime pas les accès concurrents. Même en lecture, si FFBdd.Read ouvre/ferme des commandes sur la même connexion, tu risques des exceptions "Database is locked" ou des problèmes de curseur.

Mieux : Fais une seule grosse requête SQL avec des COUNT et des GROUP BY pour tout récupérer d'un coup. Le SQL est bien plus rapide que de faire 100 mini-appels en C#./
*/
        return folders;
    }

    /// <summary>
    /// Get all directory without bookmarks
    /// </summary>
    /// <returns></returns>
    public List<Folder> GetEmptyDir()
    {
        SqliteReadResult result = FFBdd.Read(FfoxQuery.GetEmptyDir);
        return result.Result is null ? [] : ToFolderList(result.Result);
    }

    /// <summary>
    /// Get all directory only with bookmarks
    /// </summary>
    /// <returns></returns>
    public List<Folder> GetNotEmptyDir()
    {
        SqliteReadResult result = FFBdd.Read(FfoxQuery.GetNotEmptyDir);
        return result.Result is null ? [] : ToFolderList(result.Result);
    }



    // --- INFORMATION ON DIRECTORY

    /// <summary>
    /// Count bookmarks in directory (not recursive)
    /// </summary>
    /// <param name="dossier"></param>
    /// <returns>-1 if error or dossier is null - number of bookmark in specified directory</returns>
    public int NbMarkInFolder(Folder dossier)
    {
        if (dossier == null)
            return -1;

        SqliteCommand command = new(FfoxQuery.NbMarkInFolder);
        command.Parameters.AddWithValue("@ParentId", dossier.Id);

        using SqliteReadResult? read = FFBdd.ExecuteAuto(command) as SqliteReadResult;

        return read?.Result is null ? -1 : CountToInt(read.Result);
    }

    /// <summary>
    /// Count directory in specified directory (not recursive)
    /// </summary>
    /// <param name="dossier"></param>
    /// <returns>-1 if error or dossier is null - number of directory in specified directory</returns>
    public int NbDirIn(Folder dossier)
    {
        if (dossier == null)
            return -1;

        SqliteCommand command = new(FfoxQuery.NbFolderInFolder);
        command.Parameters.AddWithValue("@ParentId", dossier.Id);

        using SqliteReadResult? read = FFBdd.ExecuteAuto(command) as SqliteReadResult;

        return read?.Result is null ? -1 : CountToInt(read.Result);
    }



    // --- COUNT

    /// <summary>
    /// Count bookmarks directory
    /// </summary>
    /// <returns>number of total directories </returns>
    public int CountDirectory()
    {
        SqliteReadResult result = FFBdd.Read(FfoxQuery.CountDirectory);
        return result.Result is null ? -1 : CountToInt(result.Result);
    }

    /// <summary>
    /// Count the empty directory in database
    /// </summary>
    /// <returns>number of empty directories</returns>
    public int CountEmptyDir()
        => GetEmptyDir().Count;


    /// <summary>
    /// Count not empty directories in database
    /// </summary>
    /// <returns>number of not empty directories</returns>
    public int CountNotEmptyDir()
    {
        int empty = CountEmptyDir();
        int total = CountNotEmptyDir();

        return total - empty;
    }


    // --- UPDATE - DELETE

    /// <summary>
    /// Update folder name
    /// </summary>
    /// <param name="dossier"></param>
    /// <param name="newName"></param>
    public bool UpdateName(Folder dossier, string newName)
    {
        SqliteCommand command = new(FfoxQuery.RenameDir);
        command.Parameters.AddWithValue("@Title", dossier.Title);
        command.Parameters.AddWithValue("@Id", dossier.Id);

        SqliteWriteResult result = FFBdd.Write(command);

        if (result.IsSuccess)
            dossier.Title = newName;

        return result.IsSuccess;
    }






















    //TODO : à termeiner d'implémenter

    /// <summary>
    /// Delete folder and content
    /// </summary>
    /// <param name="dossier"></param>
    public bool DeleteDossier(Folder dossier)
    {
        if (dossier.NbMarks != 0 && dossier.NbDirectory != 0)
        {
            //FIXME : Vider l'ensemble des marks et des dossier contenu...
            return false;
        }

        SqliteCommand command = new(FfoxQuery.DeletDir);
        command.Parameters.AddWithValue("@ParentId", dossier.Id);

        return FFBdd.Write(command)?.IsSuccess ?? false;
    }

    /// <summary>
    /// Delete empty folder
    /// </summary>
    /// <returns></returns>
    public bool DeleteEmptyDir()
    {
        //FIXME : Verifier si il n'y a pas des dossier vides dans le dossier vides
        //FIXME : Requete à revoir pour le getEmptyDir()

        List<Folder> emptyDir = GetEmptyDir();

        if (emptyDir.Count == 0)
            return false;

        List<int> dirsId = [];

        foreach (Folder dossier in emptyDir)
            dirsId.Add(dossier.Id);

        string req = "DELETE FROM moz_bookmarks WHERE id IN ( '{0}' )"; //FIXME : passer plutot par des paramètre : voir 
        string values = string.Join("', '", dirsId);
        req = string.Format(req, values);

        return FFBdd.Write(req)?.IsSuccess ?? false;
    }





    public bool CreateDirectory(string name, int parent, out int? lastInsertId)
    {
        var command = new SqliteCommand("INSERT INTO moz_bookmarks(type, parent, position, title, dateAdded, lastModified, guid, syncStatus, syncChangeCounter) " +
                                        "VALUES (2, @idParent, 0, @title, @dateAdded, @lastModified, @guid, 0, 1)");
        command.Parameters.AddWithValue("@idParent", parent);
        command.Parameters.AddWithValue("@title", name);
        command.Parameters.AddWithValue("@dateAdded", GetCurrentUnixTimestamp() * 1000);
        command.Parameters.AddWithValue("@lastModified", GetCurrentUnixTimestamp() * 1000);
        command.Parameters.AddWithValue("@guid", Guid.NewGuid().ToString()); //FIXME : corriger le guid pour etre conforme firefoxs

        SqliteWriteResult result = FFBdd.Write(command);

        if (!result.IsSuccess)
        {
            lastInsertId = null;
            return false;
        }

        SqliteReadResult lastrowResult = FFBdd.Read("SELECT last_insert_rowid()");

        lastInsertId = lastrowResult.Result is null ? -1 : CountToInt(lastrowResult.Result);

        return true;
    }


    /// <summary>
    /// Crée un dossier et retourne l'ID généré via 'lastInsertId'.
    /// </summary>
    public bool CreateDirectory(Folder folder, int parentId, out int lastInsertId)
    {
        // On appelle la méthode de base (Data Access)
        bool created = CreateDirectory(folder.Title, parentId, out int? lastInsert);

        // Extraction de l'ID (0 ou -1 si échec selon votre convention)
        lastInsertId = lastInsert ?? -1;

        if (created && lastInsertId > 0)
        {
            folder.Id = lastInsertId;
            return true;
        }

        return false;
    }








































}
