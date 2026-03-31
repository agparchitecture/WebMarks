
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using Microsoft.Data.Sqlite;
using WebMarks.Core.SQLite;
using WebMarks.Models;
using WebMarks.Services.Managers.FFox;

namespace WebMarks.Services.MarksManagers.FFox.Connectors;

public class BaseConnector(FFoxDb ffoxdb)
{
    protected FFoxDb FFBdd = ffoxdb;

    internal static int[] FIREFOXTYPE => [
        1, // marquepage
        2, // dossier
    ];




    public static long GetCurrentUnixTimestamp()
    {
        DateTime unixEpoch = new(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        DateTime now = DateTime.UtcNow;
        TimeSpan timeSinceEpoch = now - unixEpoch;
        return (long)timeSinceEpoch.TotalMilliseconds;
    }


    // --- READING BACK DELEGATES

    /// <summary>
    /// Transform query result to folder list
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    protected List<Folder> ToFolderList(SqliteDataReader data) //FIXME : supprimer le datable et recupérer les index des colonnes à la place
    {
        // On charge les données dans un DataTable manuellement
        var table = new DataTable();
        table.Load(data); // Cette méthode interne remplace le DataAdapter

        List<Folder> cls = new(table.Rows.Count);

        foreach (DataRow row in table.Rows)
        {
            // Utilisation de l'index ou du nom de colonne
            int id = row[0] != DBNull.Value ? Convert.ToInt32(row[0]) : -1;
            int parent = row[1] != DBNull.Value ? Convert.ToInt32(row[1]) : 0;
            int position = row[2] != DBNull.Value ? Convert.ToInt32(row[2]) : 0;
            string name = row[3]?.ToString() ?? string.Empty;

            cls.Add(new Folder(id, parent, position, name));
        }

        return cls;
    }

    /// <summary>
    /// Transform count query result to integer
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    protected int CountToInt(SqliteDataReader data)
    {
        if (data is null || data.HasRows == false)
            return -1;

        int count = 0;

        while (data.Read())
            count = data.GetIntSafe(0, -1);

        return count;
    }
















    /// <summary>
    /// Convert select query result in list of marks
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    /// <exception cref="SQLiteException"></exception>
    public List<Mark> ToMarksList_TestPourRapide(SqliteDataReader data)
    {
        if (data == null || !data.HasRows) return [];


        //TODO : if (!HasColumns(data, ajouter les entete minimum)) sinon exception sur les lignes après si manquantes
        //    throw new Exception("les colonnes recues de la requete sont insuffisdante ne sont pas bonne");

        // 1. Récupérer les index UNE SEULE FOIS (Le secret de la vitesse)
        int bIdIdx = data.GetOrdinal("bId");
        int pIdIdx = data.GetOrdinal("pId");
        int parentIdx = data.GetOrdinal("parent");
        int urlIdx = data.GetOrdinal("url");
        int titleIdx = 7; // Vous utilisiez l'index 7 dans votre code, c'est le plus rapide

        List<Mark> temp = []; // Pré-allouer pour 40-60 lignes

        while (data.Read())
        {
            // 2. Accès direct par index et type (Zéro recherche, Zéro boxing)
            int idBookmark = data.IsDBNull(bIdIdx) ? -1 : data.GetInt32(bIdIdx);
            int placeId = data.IsDBNull(pIdIdx) ? -1 : data.GetInt32(pIdIdx);
            int parent = data.IsDBNull(parentIdx) ? -1 : data.GetInt32(parentIdx);

            string url = data.IsDBNull(urlIdx) ? "- No Value -" : data.GetString(urlIdx);
            string title = data.IsDBNull(titleIdx) ? "" : data.GetString(titleIdx);

            temp.Add(new Mark(url, title, idBookmark, parent, placeId));
        }

        return temp;
    }

    // Méthode helper pour valider la présence des colonnes
    private bool HasColumns(SqliteDataReader reader, params string[] columnNames)
    {
        var schema = reader.GetColumnSchema();
        return columnNames.All(name => schema.Any(c => c.ColumnName.Equals(name, StringComparison.OrdinalIgnoreCase)));
    }


    /// <summary>
    /// transform count query result to int
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    protected int ToInt(SqliteDataReader data)
    {
        if (data == null)
            return -1;

        int temp = -1;

        while (data.Read())
            temp = data.GetIntSafe(0, -1);

        return temp;
    }

    /// <summary>
    /// transform query result to list of int
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    protected List<int> ToListId(SqliteDataReader data)
    {
        if (data == null)
            return [];

        List<int> temp = [];

        while (data.Read())
            temp.Add(data.GetIntSafe(0, -1));

        return temp;
    }

}