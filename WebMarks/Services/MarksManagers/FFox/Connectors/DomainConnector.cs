using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

using Microsoft.Data.Sqlite;

using WebMarks.Core.SQLite;
using WebMarks.Core.UrlHelpers;
using WebMarks.Models;
using WebMarks.Services.Managers.FFox;


namespace WebMarks.Services.MarksManagers.FFox.Connectors;

public class DomainConnector(FFoxDb fFoxManager) : BaseConnector(fFoxManager), IDomainsConnector
{
    private const string SELECTPROPERTY = "p.url, Count(*)";






























    /// <summary>
    /// Get all domaines from marks
    /// </summary>
    /// <returns>List of domaine</returns>
    /*public List<Domain> DomainsFromMarks(Mark[] marks)
    {
        if (marks == null || marks.Length == 0)
            return [];

        List<Domain> result = [];

        foreach (var group in marks.GroupBy(x => x.HostName))
        {
            Domain dom = new(group.Key, group.Count());
            result.Add(dom);
        }

        return result;
    }
*/




    //--- GENERAL SELECT IN SQLITE




    /// <summary>
    /// Get all domaines from moz_places
    /// orphan link are excluded
    /// </summary>
    /// <returns>List of domaine</returns>
    public List<Domain>? AllDomaines()
    {
        string query = $"SELECT {SELECTPROPERTY} FROM moz_places as p WHERE p.id IN (SELECT fk FROM moz_bookmarks WHERE type = '1') GROUP BY rev_host";




        query = string.Format(query, SELECTPROPERTY);

        if (query is null)
            return null;
        //TODO : adapter la création des domaines en fonctions réelle des url reçues..



        return (List<Domain>)FFBdd.Read(query, ToList) ?? [];
    }

    /// <summary>
    /// Get all domaines from moz_places
    /// orphan link are included
    /// </summary>
    /// <returns>List of domaine</returns>
    public List<Domain> AllDomainesWithOrphan()
    {
        string query = "SELECT {0} FROM moz_places as p GROUP BY rev_host";
        query = string.Format(query, SELECTPROPERTY);

        return (List<Domain>)FFBdd.Read(query, ToList) ?? [];
    }

    /// <summary>
    /// Get all domaines of orphan link from moz_places
    /// </summary>
    /// <returns>List of domaine</returns>
    public List<Domain> AllDomainesOfOrphan()
    {
        string query = "SELECT {0} FROM moz_places as p WHERE p.id NOT IN (SELECT fk FROM moz_bookmarks WHERE type = '1') GROUP BY rev_host";
        query = string.Format(query, SELECTPROPERTY);

        return (List<Domain>)FFBdd.Read(query, ToList) ?? [];
    }

    /// <summary>
    /// Get domaine of specified directory id
    /// </summary>
    /// <param name="idDossier">id of directory</param>
    /// <returns>list of Domaine</returns>
    public List<Domain> GetDomainesFromDirectory(int idDossier)
    {
        string query = "SELECT {0} FROM moz_places as p INNER JOIN moz_bookmarks as b ON b.fk = p.id WHERE b.type = '1' AND b.parent = '{1}' GROUP BY p.rev_host";
        query = string.Format(query, SELECTPROPERTY, idDossier);

        return (List<Domain>)FFBdd.Read(query, ToList) ?? [];
    }

    /// <summary>
    /// Get domaine of specified directory
    /// </summary>
    /// <param name="dossier">directory</param>
    /// <returns>list of Domaine</returns>
    public List<Domain> GetDomainesFromDirectory(Folder dossier)
    {
        return GetDomainesFromDirectory(dossier.Id);
    }


    //--- VARIOUS

    /// <summary>
    /// Get all domaine with marks between values
    /// </summary>
    /// <param name="minValue"></param>
    /// <param name="maxValue"></param>
    /// <returns>List of Domaine</returns>
    public List<Domain> GetDomainesWithMarksBetween(int minValue, int maxValue)
    {
        if (minValue > maxValue) //reverse value if needed
            (minValue, maxValue) = (maxValue, minValue);

        string query = "SELECT url, Count(*) FROM moz_places GROUP BY rev_host HAVING count(*) < '{1}' AND HAVING count(*) < '{2}'";
        query = string.Format(query, SELECTPROPERTY, minValue, maxValue);

        return (List<Domain>)FFBdd.Read(query, ToList) ?? [];
    }

    /// <summary>
    /// Get domaine with marks count equal to value
    /// </summary>
    /// <param name="nbMark"></param>
    /// <returns>List of Domaine</returns>
    public List<Domain> GetDomainesWithMarksCount(int nbMark)
    {
        string query = "SELECT {0} FROM moz_places as p GROUP BY rev_host HAVING count(*) = '{1}'";
        query = string.Format(query, SELECTPROPERTY, nbMark);

        return (List<Domain>)FFBdd.Read(query, ToList) ?? [];
    }

    /// <summary>
    /// Get folder ids where a domain is located
    /// </summary>
    /// <param name="domainePattern"></param>
    /// <returns></returns>
    public List<int> GetDirectory(string domainePattern)
    {
        if (string.IsNullOrEmpty(domainePattern))
            return [];

        string query = "SELECT b.parent FROM moz_places as p INNER JOIN moz_bookmarks as b ON p.id = b.fk WHERE b.type = 1 AND p.url LIKE '%{0}%' GROUP BY b.parent";
        query = string.Format(query, domainePattern);

        return (List<int>)FFBdd.Read(query, ToListInt) ?? [];
    }

    /// <summary>
    /// Get folder ids where a list of domain is located
    /// </summary>
    /// <param name="domainesPatterns"></param>
    /// <returns>List int</returns>
    public List<int> GetDirectoriesId(string[] domainesPatterns)
    {
        if (domainesPatterns is null || domainesPatterns.Length == 0)
            return [];

        List<int> result = [];

        foreach (string s in domainesPatterns)
            result.AddRange(GetDirectory(s));

        return result.Distinct().ToList();
    }



    //--- DELEGATES FOR TREATMENT OF QUERY RESULT

    /// <summary>
    /// Convert query result to a list of domaine
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    /*protected List<Domain> ToList(SqliteDataReader data)
    {
        if (data is null)
            return [];

        List<Domain> temp = [];


        NameValueCollection nvc;

        while (data.Read())
        {
            nvc = data.GetValues();

            Domain dom = new Domain(DomaineHlp.GetHost(nvc.ToStringSafe("url", "nodomaine")), nvc.ToIntSafe("Count(*)", -1));
            temp.Add(dom); //FIXME : domaine.URI = https only ???
        }


        return temp;
    }*/

    protected List<Domain> ToList(SqliteDataReader data)
    {
        Stopwatch st = new();
        st.Start();

        if (data is null) return [];

        List<Domain> temp = [];

        while (data.Read())
        {
            // On récupère les valeurs par le nom de la colonne
            // .ToString() ou les méthodes d'extension que vous avez (ToIntSafe, etc.)
            string url = data["url"]?.ToString() ?? "nodomaine";
            int count = data["Count(*)"] != DBNull.Value ? Convert.ToInt32(data["Count(*)"]) : -1;

            Domain dom = new(DomaineInfoHelper.GetHost(url), count);
            temp.Add(dom);
        }

        st.Stop();
        System.Diagnostics.Debug.Write("req domain = " + st.ElapsedMilliseconds.ToString());

        return temp;
    }

    /// <summary>
    /// Convert query result to a list of int
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    protected List<int> ToListInt(SqliteDataReader data)
    {
        if (data == null)
            return [];

        List<int> temp = [];
        //NameValueCollection nvc;

        while (data.Read())
        {
            //nvc = data.GetValues();

            int i = /*nvc.ToIntSafe("parent", -1); */ data.GetIntSafe(0, -1);
            temp.Add(i);
        }

        return temp;
    }


}













