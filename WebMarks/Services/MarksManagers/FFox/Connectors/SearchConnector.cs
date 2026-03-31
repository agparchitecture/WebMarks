using System.Collections.Generic;

using WebMarks.Models;


namespace WebMarks.Services.MarksManagers.FFox;


public class FfoxSearch
{
    //private readonly string defaultQuery = "SELECT b.id as bId, p.id as pId, * FROM moz_bookmarks as b INNER JOIN moz_places as p ON b.fk = p.id WHERE url LIKE '%{0}%' OR b.title = '%{0}%'";
    private Dictionary<string, string> DefinedPattern { get; } = new() {
			//OK
			{ "ALL", "SELECT b.id as bId, p.id as pId, * FROM moz_bookmarks as b INNER JOIN moz_places as p ON p.id = b.fk" },
            { "DOUBLE", "SELECT b.id as bId, p.id as pId, * FROM moz_bookmarks as b INNER JOIN moz_places as p ON p.id = b.fk WHERE b.fk IN ( SELECT fk FROM moz_bookmarks GROUP BY fk HAVING COUNT(*) > 1 )" },
            { "JPG", "SELECT b.id as bId, p.id as pId, * FROM moz_bookmarks as b INNER JOIN moz_places as p ON b.fk = p.id WHERE url LIKE '%.jpg' OR b.title LIKE '%.jpg'" },
            { "PDF", "SELECT b.id as bId, p.id as pId, * FROM moz_bookmarks as b INNER JOIN moz_places as p ON b.fk = p.id WHERE url LIKE '%.pdf' OR b.title LIKE '%.pdf'" },
            { "NOTITLE", "SELECT b.id as bId, p.id as pId, * FROM moz_bookmarks as b INNER JOIN moz_places as p ON b.fk = p.id WHERE url='' or url = NULL" },
            { "ORPHAN", "SELECT b.id as bId, p.id as pId, * FROM moz_places as p INNER JOIN moz_bookmarks as b ON moz_places.Id = moz_bookmarks.fk WHERE moz_places.id NOT IN(SELECT fk FROM moz_bookmarks WHERE type = 1)" },
            { "NOHOST", "SELECT IdBookmark FROM Checks WHERE Code = @code " },
            { "REDIR", "SELECT IdBookmark FROM Checks WHERE Redirection != \"\" OR Redirection != NULL" },
            { "NOREDIR", "SELECT IdBookmark FROM Checks WHERE Redirection = \"\" OR Redirection = NULL" },
            { "SAME REDIR", "" },
            { "ERROR", "" },


            { "-3", "SELECT IdBookmark FROM Checks WHERE Code = -3"},
            { "-2", "SELECT IdBookmark FROM Checks WHERE Code = -2"},
            { "-1", "SELECT IdBookmark FROM Checks WHERE Code = -1"},
            { "!200", "SELECT IdBookmark FROM Checks WHERE Code != 200" },
            { "403", "SELECT IdBookmark FROM Checks WHERE Code = 403"},
            { "NOTFOUND", "SELECT IdBookmark FROM Checks WHERE Code = 404 OR Code = 410" },
            { "404", "SELECT IdBookmark FROM Checks WHERE Code = 404" },
            { "410", "SELECT IdBookmark FROM Checks WHERE Code = 410" },
        };

    public List<string> DefinedKeysList => [.. DefinedPattern.Keys];



    public bool TrySearch(string search, out List<Mark>? lst)
    {
        lst = null;


        return false;


        //if (string.IsNullOrEmpty(search) || 
        //    !search.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) ||
        //    !search.StartsWith("query=SELECT", StringComparison.OrdinalIgnoreCase))
        //    return false;

        //string query = (_definedPattern.TryGetValue(search, out string req)) ? GetCheckQuery(search) :GetQuery(search);

        //if (string.IsNullOrEmpty(query))
        //     return false;






        //CtlrMark ct = new CtlrMark();

        //return ct.ExecuteQuery(query);

    }













    /*private string GetCheckQuery(string search)
    {
        string query = _definedCheckPattern[search];

        CtlrCheckDb ct = new CtlrCheckDb();
        List<int> t = (List<int>)ct.ExecuteQuery(query, CtlrCheckDb.ToIntList);

        return "SELECT b.id as bId, p.id as pId, * FROM moz_bookmarks as b INNER JOIN moz_places as p ON p.id = b.fk WHERE b.id IN ( " + string.Join(", ", t) + ")";
    }

    private string GetQuery(string searchText)
    {
        if (string.IsNullOrEmpty(searchText))
            return string.Empty;

        if (_definedPattern.ContainsKey(searchText))
            return _definedPattern[searchText];

        string query = searchText.ToLower();

        if (query.StartsWith("query=", StringComparison.OrdinalIgnoreCase))
            return CheckPersonalQuery(query);

        if (query.StartsWith("*", StringComparison.OrdinalIgnoreCase))
            return DefaultQuery(query);

        query = defaultQuery;
        query = string.Format(query, searchText);

        return query;
    }




    private string CheckPersonalQuery(string search)
    {
        if (!CanExecute(search))
            return string.Empty;

        return search.Split('=').Last();
    }

    private string DefaultQuery(string query)
    {
        query = query.Replace("*", "");
        string ret = "SELECT b.id as bId, p.id as pId, * FROM moz_bookmarks as b INNER JOIN moz_places as p ON b.fk = p.id WHERE url LIKE '%{0}' OR b.title = '%{0}'";

        return string.Format(ret, query);
    }*/
}
