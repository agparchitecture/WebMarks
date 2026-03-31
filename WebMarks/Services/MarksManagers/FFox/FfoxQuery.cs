
using WebMarks.Models;

namespace WebMarks.Services.MarksManagers.FFox;

public class FfoxQuery
{

    /*
    CREATE TABLE moz_places (id INTEGER PRIMARY KEY, url LONGVARCHAR, title LONGVARCHAR, rev_host LONGVARCHAR, visit_count INTEGER DEFAULT 0, hidden INTEGER DEFAULT 0 NOT NULL, typed INTEGER DEFAULT 0 NOT NULL, frecency INTEGER DEFAULT -1 NOT NULL, last_visit_date INTEGER , guid TEXT, foreign_count INTEGER DEFAULT 0 NOT NULL, url_hash INTEGER DEFAULT 0 NOT NULL , description TEXT, preview_image_url TEXT, site_name TEXT, origin_id INTEGER REFERENCES moz_origins(id), recalc_frecency INTEGER NOT NULL DEFAULT 0, alt_frecency INTEGER, recalc_alt_frecency INTEGER NOT NULL DEFAULT 0)
    CREATE TABLE moz_bookmarks (id INTEGER PRIMARY KEY, type INTEGER, fk INTEGER DEFAULT NULL, parent INTEGER, position INTEGER, title LONGVARCHAR, keyword_id INTEGER, folder_type TEXT, dateAdded INTEGER, lastModified INTEGER, guid TEXT, syncStatus INTEGER NOT NULL DEFAULT 0, syncChangeCounter INTEGER NOT NULL DEFAULT 1)
    */

    /*
    moz_places    id, url, title, rev_host, visit_count, hidden, typed, frecency, last_visit_date , guid , 
            foreign_count, url_hash, description, preview_image_url, site_name, origin_id INTEGER 
            REFERENCES moz_origins(id), recalc_frecency INTEGER NOT NULL DEFAULT 0, alt_frecency INTEGER, recalc_alt_frecency INTEGER NOT NULL DEFAULT 0)

    moz_bookmarks id, type, fk, parent, position, title, keyword_id, folder_type, dateAdded, lastModified, guid , syncStatus, syncChangeCounter)
    */





    #region TABLE INFO

    public const string BOOKMARKS = "moz_bookmarks";
    public const string PLACES = "moz_places";

    public static class Col //TODO : EVO - Faire la meme chose pour les parametre et options...
    {
        public const string Type = "type";
        public const string Id = "Id";
        public const string Parent = "parent";
        public const string Position = "position";
        public const string Title = "title";

        public static readonly string[] All = [Id, Parent, Position, Title];

        public static string SelectCol() => string.Join(',', [Id, Parent, Position, Title]);
    }

    #endregion




    #region FOLDERS QUERY

    public const string FolderSelect = $"{Col.Id}, {Col.Parent}, {Col.Position}, {Col.Title}";

    public const string GetAllDirectory =
        $"SELECT {Col.Id}, {Col.Parent}, {Col.Position}, {Col.Title} FROM {BOOKMARKS} WHERE {BOOKMARKS}.type = 2 AND id > 1 ORDER BY {BOOKMARKS}.{Col.Parent}";

    public const string NbMarkInFolder =
        $"SELECT count(*) FROM {BOOKMARKS} WHERE {Col.Type} = 1 AND {Col.Parent} = @ParentId;";

    public const string NbFolderInFolder =
        $"SELECT count(*) FROM {BOOKMARKS} WHERE {Col.Type} = 2 AND {Col.Parent} = @ParentId;";

    public const string GetEmptyDir =
        $"SELECT {Col.Id}, {Col.Parent}, {Col.Position}, {Col.Title} FROM {BOOKMARKS} WHERE type = 2 AND id > 6 AND id NOT IN ( SELECT {Col.Parent} FROM {BOOKMARKS}) ";

    public const string GetNotEmptyDir =
        $"SELECT {Col.Id}, {Col.Parent}, {Col.Position}, {Col.Title} FROM {BOOKMARKS} WHERE type = 2 AND id > 6 AND id IN ( SELECT {Col.Parent} FROM {BOOKMARKS} ) ";

    public const string CountDirectory =
        $"SELECT Count(*) FROM {BOOKMARKS} WHERE type = 2 AND id > 6";

    //DELETE - UPDATE

    public const string DeletDir = $"DELETE FROM {BOOKMARKS} WHERE id = @DirId AND type = 2";

    public const string MoveDir = $"UPDATE {BOOKMARKS} SET parent = @NewParent WHERE id = @DirId AND type = 2";

    public const string RenameDir = $"UPDATE {BOOKMARKS} SET {Col.Title} = @Title WHERE id = @Id AND {Col.Type} = 2";

    #endregion



    #region MARKS

    private const string SELECTPROPERTY = "b.id as bId, p.id as pId, *, p.url as purl";

    public const string MarksFromFolder = $"SELECT {SELECTPROPERTY} FROM moz_bookmarks as b INNER JOIN moz_places as p ON p.id = b.fk WHERE b.type = '1' AND b.parent = $folderId;";

    public const string MarksFromFolders =
        $"SELECT {SELECTPROPERTY} FROM {BOOKMARKS} as b INNER JOIN {PLACES} as p ON p.id = b.fk WHERE b.type = '1' AND b.parent IN (@FoldersId);";

    public const string MarkFromDomain =
        $"SELECT {SELECTPROPERTY} FROM {BOOKMARKS} as b JOIN {PLACES} as p ON p.id = b.fk WHERE b.type = 1 AND p.url LIKE '%@DomainString%' OR p.url LIKE '%@DomainString' OR p.url LIKE '@DomainString%'";

    public const string MarksFromDomainAndFolders =
        $"SELECT {SELECTPROPERTY} FROM {BOOKMARKS} as b JOIN {PLACES} as p ON p.id = b.fk WHERE b.type = 1 AND b.parent = '@Dossier' AND p.url LIKE '%@Domain%'";

    public const string GetDouble =
        $"SELECT {SELECTPROPERTY} FROM {BOOKMARKS} as p INNER JOIN {PLACES} as b ON p.id = b.fk WHERE b.type = 1 GROUP BY p.url HAVING COUNT(*) > 1";

    public const string query = $"UPDATE {BOOKMARKS} SET parent = '@NewParentId' WHERE id IN ( '@param1' )"; //FIXME : à completer

    #endregion


    #region DOMAINS



    #endregion


    #region Search



    #endregion

}


