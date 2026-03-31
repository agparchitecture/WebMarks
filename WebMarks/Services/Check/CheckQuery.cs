namespace WebMarks.Services.Check;

internal static class CheckQuery
{
    // --- TABLE INFO/STRUCTURE
    public const string DEFAULTTABLENAME = "Checks";
    public static class Columns //TODO : Ajouter les parametre dans la resquete
    {
        public const string ColId = "Id";
        public const string ColIdMark = "IdBookmarK"; //FIXME : ajouter k de la bdd
        public const string ColUrl = "Url";
        public const string ColDate = "Date";
        public const string ColHostExist = "Host";
        public const string ColCode = "Code";
        public const string ColRedir = "Redirection";
        public const string ColInfo = "Info";
        public static readonly string[] All = [ColId, ColIdMark, ColUrl, ColDate, ColHostExist, ColCode, ColRedir, ColInfo];
    }

    public static class Parameters
    {
        public const string IdBookmark = "@IdBookmark";
        public const string Url = "@Url";
        public const string Date = "@Date";
        public const string Host = "@Host";
        public const string Code = "@Code";
        public const string Redirection = "@Redirection";
        public const string Info = "@Info";
        public const string Urls = "@urls"; // Pour le IN (@urls)
        public const string LimitDate = "@LimitDate"; // Pour remplacer le 86400 en dur
    }


    // --- TABLE QUERY 
    public static readonly string CreateTable =
        $"CREATE TABLE IF NOT EXISTS '{DEFAULTTABLENAME}' ( " +
        $"'{Columns.ColId}' INTEGER PRIMARY KEY AUTOINCREMENT, " +
        $"'{Columns.ColIdMark}' INTEGER NOT NULL," +
        $"'{Columns.ColUrl}' TEXT NOT NULL UNIQUE, " +
        $"'{Columns.ColDate}' INTEGER, " +
        $"'{Columns.ColHostExist}' INTEGER, " +
        $"'{Columns.ColCode}' INTEGER, " +
        $"'{Columns.ColRedir}' TEXT, " +
        $"'{Columns.ColInfo}' TEXT );";
    public static readonly string CreateIndexUrl = $"CREATE INDEX IF NOT EXISTS idx_{DEFAULTTABLENAME}_url ON {DEFAULTTABLENAME}({Columns.ColUrl})";

    public static readonly string PurgeAll = $"DELETE FROM {DEFAULTTABLENAME}";
    public static readonly string ExistTable = $"SELECT name FROM sqlite_master WHERE type='table' AND name='{DEFAULTTABLENAME}'";
    public static readonly string PurgeTable = $"DELETE FROM {DEFAULTTABLENAME}";
    public static readonly string DropTable = $"DROP TABLE IF EXISTS {DEFAULTTABLENAME}";


    // --- READ

    public static readonly string SelectFromUrl =
            $"SELECT * FROM {DEFAULTTABLENAME} WHERE {Columns.ColUrl} = @Url";

    public static readonly string SelectFromUrls =
        $"SELECT * FROM {DEFAULTTABLENAME} WHERE {Columns.ColUrl} IN ( @urls )";

    // FIXME : générer dynamiquement les paramètres
    // $"SELECT * FROM {DEFAULTTABLENAME} WHERE {Columns.ColUrl} IN ({string.Join(",", paramNames)})"

    public static readonly string SelectFromCode =
        $"SELECT * FROM {DEFAULTTABLENAME} WHERE {Columns.ColCode} = @Code";

    public static readonly string FromAgeof =
        $"SELECT * FROM {DEFAULTTABLENAME} WHERE {Columns.ColDate} > strftime('%s','now') - 86400"; //FIXME : à paramètrer 8640 moins de 24h 



    // --- WRITE

    public static readonly string InsertUrl =
            $"INSERT INTO {DEFAULTTABLENAME} (" +
            $"{Columns.ColIdMark}, " +
            $"{Columns.ColUrl}, " +
            $"{Columns.ColDate}, " +
            $"{Columns.ColHostExist}, " +
            $"{Columns.ColCode}, " +
            $"{Columns.ColRedir}, " +
            $"{Columns.ColInfo}) " +
            $"VALUES (@IdBookmark, @Url, @Date, @Host, @Code, @Redirection, @Info)";

    public static readonly string UpDateUrl =
        $"UPDATE {DEFAULTTABLENAME} SET " +
        $"{Columns.ColDate} = @Date, " +
        $"{Columns.ColHostExist} = @Host, " +
        $"{Columns.ColCode} = @Code, " +
        $"{Columns.ColRedir} = @Redirection, " +
        $"{Columns.ColInfo} = @Info " +
        $"WHERE {Columns.ColUrl} = @Url";

    public static readonly string Upsert =
        $"INSERT INTO {DEFAULTTABLENAME} (" +
        $"{Columns.ColIdMark}, " +
        $"{Columns.ColUrl}, " +
        $"{Columns.ColDate}, " +
        $"{Columns.ColHostExist}, " +
        $"{Columns.ColCode}, " +
        $"{Columns.ColRedir}, " +
        $"{Columns.ColInfo}) " +
        $"VALUES (@IdBookmark, @Url, @Date, @Host, @Code, @Redirection, @Info) " +
        $"ON CONFLICT({Columns.ColUrl}) DO UPDATE SET " +
        $"{Columns.ColDate} = excluded.{Columns.ColDate}, " +
        $"{Columns.ColHostExist} = excluded.{Columns.ColHostExist}, " +
        $"{Columns.ColCode} = excluded.{Columns.ColCode}, " +
        $"{Columns.ColRedir} = excluded.{Columns.ColRedir}, " +
        $"{Columns.ColInfo} = excluded.{Columns.ColInfo};";

    public static readonly string DeleteUrl =
        $"DELETE FROM {DEFAULTTABLENAME} WHERE {Columns.ColUrl} = @Url";

    public static readonly string Test =
        $"INSERT INTO {DEFAULTTABLENAME}(" +
        $"{Columns.ColIdMark}, " +
        $"{Columns.ColUrl}, " +
        $"{Columns.ColDate}, " +
        $"{Columns.ColHostExist}, " +
        $"{Columns.ColCode}, " +
        $"{Columns.ColRedir}, " +
        $"{Columns.ColInfo}) " +
        $"VALUES ({{0}}, {{1}}, {{2}}, {{3}}, {{4}}, {{5}}, {{6}})";

    public static readonly string Req =
        $"DELETE FROM {DEFAULTTABLENAME} WHERE {Columns.ColUrl} IN ({{0}})";

    /*
    // --- READ
        public static readonly string SelectFromUrl =
                $"SELECT * FROM {DEFAULTTABLENAME} WHERE {Columns.ColUrl} = {Parameters.Url}";

        public static readonly string SelectFromCode =
            $"SELECT * FROM {DEFAULTTABLENAME} WHERE {Columns.ColCode} = {Parameters.Code}";

        public static readonly string FromAgeof =
            $"SELECT * FROM {DEFAULTTABLENAME} WHERE {Columns.ColDate} > {Parameters.LimitDate}"; 

        // --- WRITE
        public static readonly string InsertUrl =
                $"INSERT INTO {DEFAULTTABLENAME} (" +
                $"{Columns.ColIdMark}, {Columns.ColUrl}, {Columns.ColDate}, {Columns.ColHostExist}, {Columns.ColCode}, {Columns.ColRedir}, {Columns.ColInfo}) " +
                $"VALUES ({Parameters.IdBookmark}, {Parameters.Url}, {Parameters.Date}, {Parameters.Host}, {Parameters.Code}, {Parameters.Redirection}, {Parameters.Info})";

        public static readonly string UpDateUrl =
            $"UPDATE {DEFAULTTABLENAME} SET " +
            $"{Columns.ColDate} = {Parameters.Date}, " +
            $"{Columns.ColHostExist} = {Parameters.Host}, " +
            $"{Columns.ColCode} = {Parameters.Code}, " +
            $"{Columns.ColRedir} = {Parameters.Redirection}, " +
            $"{Columns.ColInfo} = {Parameters.Info} " +
            $"WHERE {Columns.ColUrl} = {Parameters.Url}";

        public static readonly string Upsert =
            $"INSERT INTO {DEFAULTTABLENAME} (" +
            $"{Columns.ColIdMark}, {Columns.ColUrl}, {Columns.ColDate}, {Columns.ColHostExist}, {Columns.ColCode}, {Columns.ColRedir}, {Columns.ColInfo}) " +
            $"VALUES ({Parameters.IdBookmark}, {Parameters.Url}, {Parameters.Date}, {Parameters.Host}, {Parameters.Code}, {Parameters.Redirection}, {Parameters.Info}) " +
            $"ON CONFLICT({Columns.ColUrl}) DO UPDATE SET " +
            $"{Columns.ColDate} = excluded.{Columns.ColDate}, " +
            $"{Columns.ColHostExist} = excluded.{Columns.ColHostExist}, " +
            $"{Columns.ColCode} = excluded.{Columns.ColCode}, " +
            $"{Columns.ColRedir} = excluded.{Columns.ColRedir}, " +
            $"{Columns.ColInfo} = excluded.{Columns.ColInfo};";

        public static readonly string DeleteUrl =
            $"DELETE FROM {DEFAULTTABLENAME} WHERE {Columns.ColUrl} = {Parameters.Url}";
    }
    */
}
