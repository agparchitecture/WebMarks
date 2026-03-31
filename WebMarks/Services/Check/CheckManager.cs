using Microsoft.Data.Sqlite;

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

using WebMarks.Core.SQLite;
using WebMarks.Models;

namespace WebMarks.Services.Check;


internal sealed class CheckManager
{ 


    //TODO : 
    // rendre la connection private
    // Utiliser les requete de CheckQuery
    // placer en task
    // utiliser les commit et appronfondir le system de de commit et de pragma
    // diposer read.result pour disposer le datareader


    private readonly CheckDb _db = new();

    public bool IsConnected => _db.IsConnected;


    public CheckManager()
        => _db.TryConnect();

    /// <summary>
    /// Vérifie que l'URL et son check sont valides.
    /// </summary>
    /// <param name="url">Instance de <see cref="UrlBase"/> à vérifier.</param>
    /// <returns>true si l'URL et le check sont valides ; sinon false.</returns>
    private bool UrlIsValid(UrlBase url)
        => url != null && !string.IsNullOrEmpty(url.Url) && url.Check != null;

    private SqliteCommand BuildCommand(string query, UrlBase url)
    {
        var command = new SqliteCommand(query);

        command.Parameters.AddWithValue("@IdBookmark", url is Mark m ? m.IdBookmark : -1);
        command.Parameters.AddWithValue("@Url", url.Url);
        command.Parameters.AddWithValue("@Date",
            url.Check!.DateCheck == DateTime.MinValue
                ? 0
                : new DateTimeOffset(url.Check.DateCheck).ToUnixTimeSeconds());
        command.Parameters.AddWithValue("@Host", (int)url.Check.HostState);
        command.Parameters.AddWithValue("@Code", url.Check.ReturnCode);
        command.Parameters.AddWithValue("@Redirection", url.Check.UrlRedirection);
        command.Parameters.AddWithValue("@Info", url.Check.ErrorMessage);

        return command;
    }


    // --- READ QUERY

    /// <summary>
    /// Verify if a url has a check value in db
    /// </summary>
    /// <param name="url">url to find</param>
    /// <returns>true : exist - else false and on error false</returns>
    public bool CheckExist(UrlBase url) //FIXME : fusionner avec récupération du check
    {
        if (!UrlIsValid(url)) return false;

        SqliteCommand command = new(CheckQuery.SelectFromUrl);
        command.Parameters.AddWithValue("@Url", url.Url);

        using var read = _db.ExecuteAuto(command) as SqliteReadResult;

        return read?.IsSuccess == true && read.Result!.HasRows;
    }

    /// <summary>
    /// Get Check value of the url
    /// </summary>
    /// <param name="common">UrlBase to get check</param>
    /// <returns>Check value - if doesn't exist a default Check()</returns>
    public UrlCheck? GetCheck(UrlBase common)
    {
        SqliteCommand command = new(CheckQuery.SelectFromUrl);
        command.Parameters.AddWithValue("@Url", common.Url);

        using SqliteReadResult? read = _db.ExecuteAuto(command) as SqliteReadResult;

        if (read is null || read.Result is null)
            return null;

        return QueryResultConverters.ToCheck(read.Result);
    }

    /// <summary>
    /// Retourne la liste des id des mark avec le code défini
    /// </summary>
    /// <param name="code">Code à récupérer</param>
    /// <returns></returns>
    public List<int> GetCheckIdFromCode(int code)
    {
        SqliteCommand command = new(CheckQuery.SelectFromCode);
        command.Parameters.AddWithValue("@Code", code);

        using SqliteReadResult? read = _db.ExecuteAuto(command) as SqliteReadResult;

        if (read is null || read.Result is null)
            return new List<int>();

        return QueryResultConverters.ToIntList(read.Result);
    }

    /// <summary>
    /// Récupère les informations de vérification associées à une liste d'URLs.
    /// </summary>
    /// <param name="urlList">
    /// Tableau de chaînes représentant les URLs à rechercher dans la base de données.
    /// Chaque URL sera comparée à la colonne <c>Url</c>.
    /// </param>
    /// <returns>
    /// Un dictionnaire où :
    /// <list type="bullet">
    /// <item>
    /// <description>La clé est l'URL.</description>
    /// </item>
    /// <item>
    /// <description>La valeur est l'objet <see cref="UrlCheck"/> correspondant si un enregistrement existe dans la base de données.</description>
    /// </item>
    /// </list>
    /// Si aucune ligne correspondante n'est trouvée ou si la requête échoue, un dictionnaire vide est retourné.
    /// </returns>
    /// <remarks>
    /// Cette méthode génère dynamiquement des paramètres SQL pour chaque URL afin de construire
    /// en toute sécurité la clause <c>WHERE Url IN (...)</c>.  
    /// Cela permet de prévenir les injections SQL et de gérer un nombre arbitraire d'URLs.
    /// </remarks>
    public Dictionary<string, UrlCheck?> GetCheckListFromUrls(string[] urlList)
    {
        if (urlList == null || urlList.Length == 0)
            return [];

        var paramNames = urlList.Select((s, i) => $"@p{i}").ToArray();

        string query = CheckQuery.SelectFromUrls.Replace("@urls", string.Join(", ", paramNames));
        SqliteCommand command = new(query);

        for (int i = 0; i < urlList.Length; i++)
            command.Parameters.AddWithValue(paramNames[i], urlList[i]);

        using SqliteReadResult? read = _db.ExecuteAuto(command) as SqliteReadResult;

        if (read is null || read.Result is null)
            return [];

        return QueryResultConverters.ToDictionnary(read.Result);
    }


    // --- WRITE QUERY

    /// <summary>
    /// Insert check in database
    /// Update if exist
    /// </summary>
    /// <param name="url">ur to insert</param>
    /// <returns></returns>
    public bool InsertOrUpdateCheck(UrlBase url) //FIXME : voir si on peut supprimer
    {
        if (!UrlIsValid(url)) return false;

        if (url.Check is null) //on supprime la ligne
            return DeleteCheck(url);

        return CheckExist(url) ?  //FIXME : éviter de faire une query à chaque fois => ajouter bool fromDb dans UrlCheck
                Update(url) :
                Insert(url);
    }

    /// <summary>
    /// Insert or update check in database avec ON CONFLIT
    /// </summary>
    /// <param name="url">url to insert</param>
    /// <returns></returns>
    public bool UpsertCheck(UrlBase url)
    {
        if (!UrlIsValid(url)) return false;

        var command = BuildCommand(CheckQuery.Upsert, url);
        return _db.ExecuteAuto(command).IsSuccess;
    }


    /// <summary>
    /// Update data of a url
    /// </summary>
    /// <param name="url">url to update</param>
    /// <returns>false if error</returns>
    private bool Update(UrlBase url)
    {
        if (!UrlIsValid(url)) return false;

        var command = BuildCommand(CheckQuery.UpDateUrl, url);
        return _db.ExecuteAuto(command).IsSuccess;
    }

    /// <summary>
    /// Insert check in database
    /// </summary>
    /// <param name="url">url to insert</param>
    /// <returns>false on error</returns>
    private bool Insert(UrlBase url)
    {
        if (!UrlIsValid(url)) return false;

        var command = BuildCommand(CheckQuery.InsertUrl, url);
        return _db.ExecuteAuto(command).IsSuccess;
    }


    /// <summary>
    /// Delete from Checks table the url in parameter
    /// </summary>
    /// <param name="url">Mark or domaine to delete from check</param>
    /// <returns>bool : true deleteted - other false</returns>
    public bool DeleteCheck(UrlBase url)
    {
        if (url is null || string.IsNullOrEmpty(url.Url))
            return false;

        SqliteCommand command = new(CheckQuery.DeleteUrl);
        command.Parameters.AddWithValue("@Url", url.Url);

        return _db.ExecuteAuto(command).IsSuccess;
    }

    /// <summary>
    /// Insère ou met à jour en masse un tableau de <see cref="UrlBase"/> dans la base.
    /// Utilise une transaction et un UPSERT pour être rapide et sûr.
    /// </summary>
    /// <param name="urls">Tableau ou liste d'URLs à insérer ou mettre à jour.</param>
    /// <returns>true si toutes les lignes ont été insérées/mises à jour avec succès ; sinon false.</returns>
    public bool UpsertCheckList(IEnumerable<UrlBase> urls)
    {
        if (_db.Connect is null || urls == null || !urls.Any())
            return false;

        using var transaction = _db.Connect.BeginTransaction();

        try
        {
            foreach (var url in urls)
            {
                if (!UrlIsValid(url))
                    continue;

                // Crée la commande pour l'UPSERT
                using var command = BuildCommand(CheckQuery.Upsert, url);
                command.Transaction = transaction;

                // Exécute la commande
                var result = _db.ExecuteAuto(command);
                if (!result.IsSuccess)
                {
                    transaction.Rollback();
                    return false;
                }
            }

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw; // ou retourne false selon ton besoin
        }
    }

}
