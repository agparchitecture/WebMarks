using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;
using WebMarks.Core.SQLite;
using WebMarks.Models;
using WebMarks.Services.Managers.FFox;

/*Ta classe est l'exemple parfait pour l'utilisation des
Partial Classes couplée à une méthode générique de plomberie.
Actuellement, chaque méthode répète : using command, Parameters.Add, ExecuteAuto, ToMarksList. En centralisant cela, tu vas réduire tes 800 lignes de moitié.
Étape 1 : Le fichier principal (MarksConnector.cs)
Ici, on place le constructeur et la fameuse méthode "Magique" qui gère toute la répétition SQLite.
csharp

public partial class MarksConnector(FFoxDb fFoxManager) : BaseConnector(fFoxManager), IConnector, IMarksConnector
{
    /// <summary>
    /// Centralise l'exécution des requêtes SELECT pour éviter la répétition de code.
    /// </summary>
    private List<Mark> ExecuteMarkQuery(string sql, Action<SqliteParameterCollection>? addParams = null)
    {
        using SqliteCommand command = new(sql);
        addParams?.Invoke(command.Parameters);

        using var result = FFBdd.ExecuteAuto(command) as SqliteReadResult;
        return result?.Result is null ? [] : ToMarksList_TestPourRapide(result.Result);
    }
}

Utilisez le code avec précaution.
Étape 2 : Le fichier des lectures (MarksConnector.Queries.cs)
Regarde comme tes méthodes deviennent courtes et lisibles :
csharp

public partial class MarksConnector 
{
    public List<Mark> FromFolder(Folder folder)
    {
        if (folder is null) return [];
        return ExecuteMarkQuery(FfoxQuery.MarksFromFolder, p => p.AddWithValue("$folderId", folder.Id));
    }

    public List<Mark> FromFolders(IEnumerable<Folder> folders)
    {
        var ids = folders.Select(f => f.Id).ToList();
        if (ids.Count == 0) return [];

        var paramNames = string.Join(", ", ids.Select((_, i) => $"@id{i}"));
        string query = FfoxQuery.MarksFromFolders.Replace("@FoldersId", paramNames);

        return ExecuteMarkQuery(query, p => {
            for (int i = 0; i < ids.Count; i++) p.AddWithValue($"@id{i}", ids[i]);
        });
    }

    public List<Mark> FromDomaineAndDir(Folder dossier, string domaine)
    {
        return ExecuteMarkQuery(FfoxQuery.MarksFromDomainAndFolders, p => {
            p.AddWithValue("@Dossier", dossier.Id);
            p.AddWithValue("@Domain", domaine);
        });
    }

    public List<Mark> Double() => ExecuteMarkQuery(FfoxQuery.GetDouble);
}

Utilisez le code avec précaution.
Étape 3 : Le fichier des écritures (MarksConnector.Commands.cs)
Pour tes méthodes MoveMarks ou Update, tu peux créer une méthode similaire ExecuteWrite qui renvoie un bool (nombre de lignes affectées > 0).
csharp

public partial class MarksConnector
{
    public bool MoveMarks(Mark[] marks, int newParent)
    {
        if (marks.Length == 0) return false;
        
        var ids = marks.Select(x => x.IdBookmark).ToList();
        var paramNames = string.Join(", ", ids.Select((_, i) => $"@m{i}"));
        string sql = $"UPDATE moz_bookmarks SET parent = @parent WHERE id IN ({paramNames})";

        using SqliteCommand command = new(sql);
        command.Parameters.AddWithValue("@parent", newParent);
        for (int i = 0; i < ids.Count; i++) command.Parameters.AddWithValue($"@m{i}", ids[i]);

        // Supposons que FFBdd.Write renvoie le nombre de lignes
        return FFBdd.Write(command) == marks.Length;
    }
}

Utilisez le code avec précaution.
Bénéfices immédiats :

    Réduction de volume : Chaque méthode SELECT passe de 10-12 lignes à seulement 2 ou 3 lignes.
    Sécurité : Tu ne risques plus d'oublier de Dispose une commande ou un résultat.
    Maintenance : Si tu décides de changer la façon dont tu mappes tes objets (ex: passer de ToMarksList à une autre version plus rapide), tu ne modifies qu'un seul endroit (la méthode ExecuteMarkQuery).

Souhaites-tu que je t'aide à créer :

    La méthode ExecuteWrite pour simplifier tes UPDATE et DELETE ?
    La structure complète des 4 fichiers partial prête à copier-coller ?
    La logique de recherche textuelle avec les % bien placés ?*/

namespace WebMarks.Services.MarksManagers.FFox.Connectors;

public class MarksConnector(FFoxDb fFoxManager) : BaseConnector(fFoxManager), IMarksConnector
{
    //TODO : EVO
    // Create some async method
    // Add some statistique
    // Securité : Il ne faut jamais mettre le % directement dans ta chaîne SQL (pour éviter les injections et les erreurs de syntaxe), mais l'ajouter à la valeur du paramètre.
    /*
    string searchTerm = "github";
    // On entoure le terme de % pour chercher "contient"
    string filter = $"%{searchTerm}%";

    SqliteCommand command = FFBdd.CreateCommand(
        "SELECT * FROM moz_bookmarks WHERE title LIKE @search"
    );

    // C'est ici qu'on injecte les % via la valeur du paramètre
    command.Parameters.AddWithValue("@search", filter);
    */
    //https://stackoverflow.com/questions/11563869/update-multiple-rows-with-different-values-in-a-single-sql-query



    //--- SELECT

    /// <summary>
    /// Récupère la liste des marque-pages contenus dans un dossier spécifique.
    /// </summary>
    /// <param name="folder">L'objet <see cref="Folder"/> représentant le dossier cible.</param>
    /// <returns>Une liste de <see cref="Mark"/> trouvés dans le dossier ; une liste vide si le dossier est nul ou vide.</returns>
    public List<Mark> FromFolder(Folder folder)
    {
        if (folder is null)
            return [];

        SqliteCommand command = FFBdd.CreateCommand(FfoxQuery.MarksFromFolder);
        command.Parameters.AddWithValue("$folderId", folder.Id);

        var result = FFBdd.ExecuteAuto(command) as SqliteReadResult;

        return result?.Result is null ? [] : ToMarksList_TestPourRapide(result.Result);
    }

    /// <summary>
    /// Récupère de manière groupée les marque-pages provenant de plusieurs dossiers.
    /// </summary>
    /// <param name="folders">Une énumération de dossiers dont on souhaite extraire les marque-pages.</param>
    /// <returns>Une liste consolidée de <see cref="Mark"/> ; une liste vide si aucun dossier n'est fourni.</returns>
    /// <remarks>
    /// Cette méthode utilise l'opérateur SQL <c>IN</c> avec des paramètres dynamiques (@id0, @id1...) 
    /// pour optimiser les performances et éviter les injections SQL.
    /// </remarks>
    public List<Mark> FromFolders(IEnumerable<Folder> folders)
    {
        // 1. On extrait uniquement les IDs numériques (ex: long ou int)
        var idsList = folders.Select(f => f.Id).ToList();
        if (idsList.Count == 0) return [];

        // 2. Création des noms de paramètres (@id0, @id1...)
        var paramNames = string.Join(", ", idsList.Select((_, i) => $"@id{i}"));

        // 3. Injection dans la requête (remplace le placeholder par la liste des paramètres)
        string query = FfoxQuery.MarksFromFolders.Replace("@FoldersId", paramNames);

        using SqliteCommand command = new(query);

        // 4. On ajoute la valeur numérique de chaque ID aux paramètres de la commande
        for (int i = 0; i < idsList.Count; i++)
        {
            command.Parameters.AddWithValue($"@id{i}", idsList[i]);
        }

        using SqliteReadResult? result = FFBdd.ExecuteAuto(command) as SqliteReadResult;

        return result?.Result is null ? [] : ToMarksList_TestPourRapide(result.Result);
    }

    /// <summary>
    /// Récupère les marks depuis le nom de domaine
    /// </summary>
    /// <param name="domaine"></param>
    /// <returns></returns>
    protected List<Mark> FromDomain(string domaine)
    {
        using SqliteCommand command = new(FfoxQuery.MarkFromDomain);
        command.Parameters.AddWithValue("@DomainString", domaine);

        using SqliteReadResult? result = FFBdd.ExecuteAuto(command) as SqliteReadResult;

        return result?.Result is null ? [] : ToMarksList_TestPourRapide(result.Result);
    }

    /// <summary>
    /// Get mark from folder and specifierd domaine
    /// </summary>
    /// <param name="dossier"></param>
    /// <param name="domaine"></param>
    /// <returns></returns>
    public List<Mark> FromDomaineAndDir(Folder dossier, string domaine)
    {
        using SqliteCommand command = new(FfoxQuery.MarksFromDomainAndFolders);
        command.Parameters.AddWithValue("@Dossier", dossier.Id);
        command.Parameters.AddWithValue("@Domain", domaine);

        using SqliteReadResult? result = FFBdd.ExecuteAuto(command) as SqliteReadResult;

        return result?.Result is null ? [] : ToMarksList_TestPourRapide(result.Result);
    }

    /// <summary>
    /// Get all double marks
    /// </summary>
    /// <returns></returns>
    /// <remarks>The query only returns duplicates with the same strict url. Find a solution to get a double url with and without anchors.</remarks>
    public List<Mark> Double()
    {
        using SqliteCommand command = new(FfoxQuery.GetDouble);
        using SqliteReadResult? result = FFBdd.ExecuteAuto(command) as SqliteReadResult;

        return result?.Result is null ? [] : ToMarksList_TestPourRapide(result.Result);
    }

    public List<Mark> FromDomain(Domain domain) //FIXME : à implémenter
    {
        //HostInfo host = new(domain.Url);
        //FIXME :  basé sur le host
        return [];
    }

    public List<Mark> Fromsearch(string search) //FIXME : à implémenter
    {
        return [];
    }


    // --- MOVE 
    /// <summary>
    /// Change parent folder marks
    /// </summary>
    /// <param name="marks"></param>
    /// <param name="dossier"></param>
    /// <returns></returns>
    public bool MoveMarks(Mark[] marks, Folder dossier)
    {
        if (dossier == null || marks.Length == 0)
            return false;

        return MoveMarks(marks, dossier.Id);
    }

    /// <summary>
    /// Change parent folder marks
    /// </summary>
    /// <param name="marks"></param>
    /// <param name="newParent"></param>
    /// <returns></returns>
    public bool MoveMarks(Mark[] marks, int newParent)
    {
        //TODO : check if folder exist before try to change

        /*if (marks.Length == 0 || newParent < 1) //TODO : check parent?
            return false;

        List<int> lstIn = marks.Select(x => x.IdBookmark).Distinct().ToList();

        string query = "UPDATE moz_bookmarks SET parent = '{0}' WHERE id IN ( '{1}' )";
        query = string.Format(query, newParent, string.Join("', '", lstIn));

        int lines = FFBdd.Write(query);

        return marks.Length == lines;*/

        return false; //FIXME : à implémenter
    }

}















/*
        /// <summary>
        /// Delete marks from the database
        /// </summary>
        /// <param name="mark">Mark[] : array of marks to be deleted from the database</param>
        /// <returns>true - false if errors occured</returns>
        public void DeleteMarks(Mark[] marks)
        {
            if (marks?.Length == 0)
                return;

            List<int> doubleId = GetDoubleId();
            List<Mark> simple = new List<Mark>();
            List<Mark> withDouble = new List<Mark>();

            foreach (Mark ma in marks)
            {
                if (doubleId.Contains(ma.IdBookmark))
                    withDouble.Add(ma);
                else
                    simple.Add(ma);
            }

            if (simple.Count != 0)
                DeleteNoDouble(simple.ToArray());

            foreach (Mark mark in withDouble)
                DeleteMark(mark);

        }

        /// <summary>
        /// Delete the mark from the database
        /// </summary>
        /// <param name="mark">marks to be deleted from the database</param>
        /// <returns></returns>
        protected bool DeleteMark(Mark mark)
        {
            //WARNiNG : delete only in moz_bookmarks if there are duplicates to not create orphans link in moz_places

            if (mark == null)
                return false;

            bool hasDouble = HasDouble(mark); //Keep always before delete from bookmark else no double exist

            string queryForBookmarks = "DELETE FROM moz_bookmarks WHERE id = '" + mark.IdBookmark + "'";
            bool resultBookmark = FFBdd.Write(queryForBookmarks) == 1;

            bool resultPlaces = true;
            if (/*resultBookmark &&*/ /* !hasDouble) //if no double delete url from moz_places
            {
                string queryForPlaces = "DELETE FROM moz_places WHERE id = '" + mark.IdPlace + "'";
                resultPlaces = FFBdd.Write(queryForPlaces) == 1;
            }

            return resultBookmark && resultPlaces;
        }

        /// <summary>
        /// Delete marks from database
        /// Warning must create title orphan if double in list
        /// </summary>
        /// <param name="marks"></param>
        /// <returns></returns>
        protected bool DeleteNoDouble(Mark[] marks)
        {
            //FIXME : si le mark page est un orphelin ne pas supprimer de moz_bookmark...

            if (marks.Length == 0)
                return true;


            // create query for delete in in moz_bookmarks
            int[] idBookmark = marks.Select(x => x.IdBookmark).Distinct().ToArray();
            string queryBookmarks = "DELETE FROM moz_bookmarks WHERE id IN ( '{0}' );";
            queryBookmarks = string.Format(queryBookmarks, string.Join("', '", idBookmark));

            // create query for delete in in moz_places
            int[] placeId = marks.Select(x => x.IdPlace).Distinct().ToArray();
            string queryPlaces = "DELETE FROM moz_places WHERE id IN ( '{0}' );";
            queryPlaces = string.Format(queryPlaces, string.Join("', '", placeId));

            //Check if same line in queries
            if (idBookmark.Length != placeId.Length)
                throw new ArgumentException("Error in length of title and places");

            //Execute queries
            int nbBookmarks = FFBdd.Write(queryBookmarks);
            int nbPlaces = FFBdd.Write(queryPlaces);

            return nbBookmarks == nbPlaces;
        }



        /// <summary>
        /// Update title for specified mark
        /// mark must be updated before calling function
        /// </summary>
        /// <param name="mark"></param>
        /// <returns></returns>
        public bool UpdateTitle(Mark mark)
        {
            if (mark == null)
                return false;

            string query = "UPDATE moz_bookmarks SET title = '{0}' WHERE id = '{1}'";
            query = string.Format(query, mark.Title, mark.IdBookmark);

            return FFBdd.Write(query) == 1;
        }


        //--- DOUBLE	



        /// <summary>
        /// Get all id who's in double
        /// </summary>
        /// <returns></returns>
        public List<int> GetDoubleId()
        {
            string query = "SELECT id FROM moz_bookmarks WHERE fk in (SELECT fk FROM moz_bookmarks GROUP BY fk having Count(*) > 1)";

            return (List<int>)FFBdd.Read(query, ToListId);
        }

        /// <summary>
        /// Check if url has double in bookmarks db
        /// </summary>
        /// <param name="mark"></param>
        /// <returns>true if the url is duplicated otherwise false</returns>
        public bool HasDouble(Mark mark)
        {
            if (mark == null)
                return false;

            string req = "SELECT Count(*) FROM moz_bookmarks WHERE type = 1 AND fk = '{0}'";
            req = string.Format(req, mark.IdPlace);

            int i = ToInt((SQLiteDataReader)FFBdd.Read(req));

            return i > 1;
        }

        /// <summary>
        /// Get marks in double from specified folder
        /// </summary>
        /// <param name="dossier"></param>
        /// <returns></returns>
        public List<Mark> DoubleInDir(Folder dossier)
        {
            string req = "SELECT {0} FROM moz_places as p INNER JOIN moz_bookmarks as b ON p.id = b.fk WHERE b.type = 1 AND b.parent = '{1}' GROUP BY p.url HAVING COUNT(*) > 1";
            req = string.Format(req, SELECTPROPERTY, dossier.Id);

            return (List<Mark>)FFBdd.Read(req, ToList);
        }




        //--- ORPHANS

        /// <summary>
        /// Get all url orphan marks in database
        /// </summary>
        /// <returns></returns>
        public List<Mark> GetOrphanUrl()
        {
            string req = "SELECT {0} FROM moz_places as p LEFT OUTER JOIN moz_bookmarks as b ON b.fk = p.id WHERE p.id NOT IN (SELECT fk FROM moz_bookmarks WHERE type = 1)";
            req = string.Format(req, SELECTPROPERTY);

            return ToList((SQLiteDataReader)FFBdd.Read(req)); //FIXME : plante car la colonne titre n'est pas en 7 eme position dans tolist
        }

        /// <summary>
        /// Count the url orphan in database
        /// </summary>
        /// <returns></returns>
        public int OrphanUrlCount()
        {
            return GetOrphanUrl().Count;
        }

        /// <summary>
        /// Get all title orphan marks in database
        /// </summary>
        /// <returns></returns>
        public List<Mark> OrphanTitle()
        {
            //TODO : create method
            throw new NotImplementedException();
        }


        public List<Mark> GetBrokenBookmarks()
        {
            string req = "SELECT * FROM moz_bookmarks WHERE moz_bookmarks.type = 1 AND moz_bookmarks.fk NOT IN (SELECT moz_places.id from moz_places)";
            return null;
        }



        /// <summary>
        /// Count the orphan in database
        /// </summary>
        /// <returns></returns>
        public int CountOrphanTitle()
        {
            return OrphanTitle().Count;
        }

        /// <summary>
        /// count marks in database
        /// </summary>
        /// <returns></returns>
        public int CountMarks()
        {
            string req = "SELECT count(*) FROM moz_bookmarks WHERE type = 1"; //FIXME : voir uniquement le type

            return ToInt((SQLiteDataReader)FFBdd.Read(req));
        }









        //titre sans url
        //SELECT * FROM moz_bookmarks WHERE fk NOT IN ( SELECT id FROM moz_places )




        public List<Mark> GetOrphan()
        {
            string req = "SELECT {0} FROM moz_places as p LEFT OUTER JOIN moz_bookmarks as b ON b.fk = p.id WHERE p.id NOT IN (SELECT fk FROM moz_bookmarks WHERE type = 1)";
            req = string.Format(req, SELECTPROPERTY);

            SQLiteDataReader data = (SQLiteDataReader)FFBdd.Read(req);

            if (data == null)
                return new List<Mark>();

            List<Mark> lst = new List<Mark>();

            NameValueCollection nvc = data.GetValues();
            if (!nvc.Exists(new string[3] { "pId", "bId", "url" }))
                throw new SQLiteException("query error : pId or bId don't exist in query result");

            while (data.Read()) //BASED ON SELECTPROPERTY
            {
                nvc = data.GetValues();

                int idBookmark = nvc.ToIntSafe("bId", -1);
                int placeId = nvc.ToIntSafe("pId", -1);
                string url = nvc.ToStringSafe("url", "- No Value -");
                string title = data.GetStringSafe(3, "");

                lst.Add(new Mark(idBookmark, -1, title, placeId, url, new Check()));
            }

            return lst;
        }

        public async void RestoreOrphan(int parentId, System.Windows.Forms.ProgressBar pb) //update via delegate???
        {
            await Task.Run(() =>
            {
                List<Mark> lst = GetOrphan();

                if (lst == null || lst.Count == 0)
                    return;

                Mark m;
                if (pb.InvokeRequired)
                    pb.Invoke((System.Windows.Forms.MethodInvoker)delegate { pb.Value = 0; pb.Maximum = lst.Count; });

                for (int i = 0; i < lst.Count; i++)
                {
                    if (pb.InvokeRequired)
                        pb.Invoke((System.Windows.Forms.MethodInvoker)delegate { pb.Value = i; });

                    m = lst[i];

                    var command = new SQLiteCommand("INSERT INTO moz_bookmarks(type, fk, parent, position, title, dateAdded, lastModified, guid, syncStatus, syncChangeCounter) " +
                                                    "VALUES (1, @idPlace, @idParent, @place, @url, @dateAdded, @lastModified, @guid, 0, 1)");
                    command.Parameters.AddWithValue("@idPlace", m.IdPlace);
                    command.Parameters.AddWithValue("@idParent", parentId);
                    command.Parameters.AddWithValue("@place", i);
                    command.Parameters.AddWithValue("@url", m.Url);
                    command.Parameters.AddWithValue("@dateAdded", GetCurrentUnixTimestamp() * 1000000);
                    command.Parameters.AddWithValue("@lastModified", GetCurrentUnixTimestamp() * 1000000);
                    command.Parameters.AddWithValue("@guid", Guid.NewGuid().ToString().Remove('-'));

                    FFBdd.Write(command);
                }

            });

        }


        public async void RestoreOrphan(List<Mark> lst, int parentId, System.Windows.Forms.ProgressBar pb) //update via delegate???
        {
            if (lst == null || lst.Count == 0)
                return;

            await Task.Run(() =>
            {

                if (lst == null || lst.Count == 0)
                    return;

                Mark m;
                if (pb.InvokeRequired)
                    pb.Invoke((System.Windows.Forms.MethodInvoker)delegate { pb.Value = 0; pb.Maximum = lst.Count; });

                for (int i = 0; i < lst.Count; i++)
                {
                    if (pb.InvokeRequired)
                        pb.Invoke((System.Windows.Forms.MethodInvoker)delegate { pb.Value = i; });

                    m = lst[i];

                    var command = new SQLiteCommand("INSERT INTO moz_bookmarks(type, fk, parent, position, title, dateAdded, lastModified, guid, syncStatus, syncChangeCounter) " +
                                                    "VALUES (1, @idPlace, @idParent, @place, @url, @dateAdded, @lastModified, @guid, 0, 1)");
                    command.Parameters.AddWithValue("@idPlace", m.IdPlace);
                    command.Parameters.AddWithValue("@idParent", parentId);
                    command.Parameters.AddWithValue("@place", i);
                    command.Parameters.AddWithValue("@url", m.Url);
                    command.Parameters.AddWithValue("@dateAdded", GetCurrentUnixTimestamp());
                    command.Parameters.AddWithValue("@lastModified", GetCurrentUnixTimestamp());
                    command.Parameters.AddWithValue("@guid", Guid.NewGuid().ToString());

                    FFBdd.Write(command);
                }

            });

        }

        public bool InsertMark(string url, string title, int parentId = 2, int place = 0)
        {
            Mark m = new Mark(title, url)
            {
                Parent = parentId
            };

            return InsertMark(m);
        }

        public bool InsertMark(Mark mark, int parentId = 2, int place = 0)
        {
            //TODO : Rollback on error
            //TODO : inverser ordre d'abords la place puis le bookmark

            if (mark == null || string.IsNullOrEmpty(mark.Url))
                return false;

            //insert in table bookmark and return if error
            int lastInsertId = InsertBookmark(mark, parentId, place);
            if (lastInsertId < 0)
                return false;

            mark.ChangeBookmarkId(lastInsertId);
            lastInsertId = InsertPlace(mark);

            mark.IdPlace = lastInsertId;

            return lastInsertId >= 0;
        }



        protected int InsertBookmark(Mark mark, int parentId = 2, int place = 0)
        {
            if (mark == null || string.IsNullOrEmpty(mark.Url))
                return -1;

            var command = new SQLiteCommand("INSERT INTO moz_bookmarks (type, fk, parent, position, title, dateAdded, lastModified, guid, syncStatus, syncChangeCounter) " +
                                            "VALUES (1, @idPlace, @idParent, @place, @url, @dateAdded, @lastModified, @guid, 0, 1)");
            command.Parameters.AddWithValue("@idPlace", mark.IdPlace);
            command.Parameters.AddWithValue("@idParent", parentId);
            command.Parameters.AddWithValue("@place", place);
            command.Parameters.AddWithValue("@url", mark.Url);
            command.Parameters.AddWithValue("@dateAdded", GetCurrentUnixTimestamp() * 1000000);
            command.Parameters.AddWithValue("@lastModified", GetCurrentUnixTimestamp() * 1000000);
            command.Parameters.AddWithValue("@guid", Guid.NewGuid().ToString());


            /*string temp = command.CommandText;

            foreach (var param in command.Parameters)
            {
                temp += Environment.NewLine + (param.Key + ": " + param.Value.ToString());
            }*/ /*


            System.Windows.Forms.MessageBox.Show(command.CommandText);

            //get return of write

            FFBdd.Write(command);

            command = new SQLiteCommand("SELECT last_insert_rowid()")
            {
                Connection = FFBdd.Connection
            };
            int lastInsertId = Convert.ToInt32(command.ExecuteScalar());

            if (lastInsertId == 0)//Error
                lastInsertId = -1;

            return lastInsertId;
        }


        protected int InsertPlace(Mark mark)
        {
            //CREATE TABLE moz_places (   id INTEGER PRIMARY KEY, url LONGVARCHAR, title LONGVARCHAR, rev_host LONGVARCHAR, visit_count INTEGER DEFAULT 0, hidden INTEGER DEFAULT 0 NOT NULL, typed INTEGER DEFAULT 0 NOT NULL, frecency INTEGER DEFAULT -1 NOT NULL, last_visit_date INTEGER , guid TEXT, foreign_count INTEGER DEFAULT 0 NOT NULL, url_hash INTEGER DEFAULT 0 NOT NULL , description TEXT, preview_image_url TEXT, site_name TEXT, origin_id INTEGER REFERENCES moz_origins(id))

            string insertQuery = "INSERT INTO moz_places (url, title, rev_host, guid, url_hash, origin_id)" +
                                "VALUES  (@url, @title, @rev_host, @guid, @url_hash, 1)";

            var command = new SQLiteCommand(insertQuery);
            command.Parameters.AddWithValue("@url", mark.Url); //GetHost
            command.Parameters.AddWithValue("@title", mark.Title);
            command.Parameters.AddWithValue("@rev_host", mark.Url); //FIXME reverse Host
            command.Parameters.AddWithValue("@guid", Guid.NewGuid().ToString());
            command.Parameters.AddWithValue("@url_hash", mark.Url);

            FFBdd.Write(command);

            command = new SQLiteCommand("SELECT last_insert_rowid()")
            {
                Connection = FFBdd.Connection
            };
            int lastInsertId = Convert.ToInt32(command.ExecuteScalar());

            if (lastInsertId == 0)//Error
                lastInsertId = -1;

            return lastInsertId;
        }

        public static string Reverse(string s)
        {
            char[] charArray = s.ToCharArray();
            Array.Reverse(charArray);
            return new string(charArray);
        }

        public bool UpdateFromRedirection(Mark mark)
        {
            if (mark == null || string.IsNullOrEmpty(mark.Chk.UrlRedirection))
                return false;

            string query = "UPDATE moz_places SET url = @redir WHERE id = @idPlace";
            var command = new SQLiteCommand(query);
            command.Parameters.AddWithValue("@redir", mark.Chk.UrlRedirection);
            command.Parameters.AddWithValue("@idPlace", mark.IdPlace);

            return FFBdd.Write(command) > 1;
        }

        /// <summary>
        /// Update url for specified mark
        /// mark must be updated before calling function
        /// </summary>
        /// <param name="mark"></param>
        /// <returns></returns>
        public bool UpdateUrl(Mark mark)
        {
            if (mark == null)
                return false;

            string query = "UPDATE moz_places SET url = '{0}' WHERE id = '{1}'";
            query = string.Format(query, mark.Url, mark.IdBookmark);

            return FFBdd.Write(query) > 1;
        }

        #region Insert mark domaine

        public void InsertMarkFromDownload(string url, int idParent = 2, int position = 0)
        {
            int idPlace = InsertPlaceOK(url);
            InsertBookmarkOK(idPlace, url, idParent, position);
        }

        protected int InsertPlaceOK(string url)
        {
            string insertQuery = "INSERT INTO moz_places (url, title, rev_host, guid, url_hash, origin_id)" +
                                "VALUES  (@url, @title, @rev_host, @guid, @url_hash, 1)";

            var command = new SQLiteCommand(insertQuery);
            command.Parameters.AddWithValue("@url", url); //GetHost
            command.Parameters.AddWithValue("@title", string.Empty);
            command.Parameters.AddWithValue("@rev_host", UrlHlp.GetRevHost(url)); //FIXME reverse Host
            command.Parameters.AddWithValue("@guid", Guid.NewGuid().ToString());
            command.Parameters.AddWithValue("@url_hash", url.GetHashCode());

            FFBdd.Write(command);

            command = new SQLiteCommand("SELECT last_insert_rowid()")
            {
                Connection = FFBdd.Connection
            };
            int lastInsertId = Convert.ToInt32(command.ExecuteScalar());

            if (lastInsertId == 0)//Error
                lastInsertId = -1;

            return lastInsertId;
        }


        protected int InsertBookmarkOK(int idPlace, string url, int parentId = 2, int position = 0)
        {
            if (string.IsNullOrEmpty(url))
                return -1;

            var command = new SQLiteCommand("INSERT INTO moz_bookmarks (type, fk, parent, position, title, dateAdded, lastModified, guid, syncStatus, syncChangeCounter) " +
                                            "VALUES (1, @idPlace, @idParent, @place, @url, @dateAdded, @lastModified, @guid, 0, 1)");
            command.Parameters.AddWithValue("@idPlace", idPlace);
            command.Parameters.AddWithValue("@idParent", parentId);
            command.Parameters.AddWithValue("@place", position);
            command.Parameters.AddWithValue("@url", url);
            command.Parameters.AddWithValue("@dateAdded", GetCurrentUnixTimestamp() * 1000000);
            command.Parameters.AddWithValue("@lastModified", GetCurrentUnixTimestamp() * 1000000);
            command.Parameters.AddWithValue("@guid", Guid.NewGuid().ToString());


            /*string temp = command.CommandText;

            foreach (var param in command.Parameters)
            {
                temp += Environment.NewLine + (param.Key + ": " + param.Value.ToString());
            }*/ /*


            //System.Windows.Forms.MessageBox.Show(command.CommandText);

            //get return of write

            FFBdd.Write(command);

            command = new SQLiteCommand("SELECT last_insert_rowid()")
            {
                Connection = FFBdd.Connection
            };
            int lastInsertId = Convert.ToInt32(command.ExecuteScalar());

            if (lastInsertId == 0)//Error
                lastInsertId = -1;

            return lastInsertId;
        }


        #endregion

    }*/


