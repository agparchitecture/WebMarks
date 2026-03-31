using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;

using Microsoft.Data.Sqlite;

using ReactiveUI;


namespace WebMarks.Core.SQLite;

//https://www.sqlitetutorial.net


/// <summary>
/// Fournit une classe de base abstraite pour la gestion d'une base de données SQLite.
/// Intègre le support pour la réactivité (ReactiveUI) et la libération des ressources (IDisposable).
/// </summary>
public abstract class Sqlite : ReactiveObject, IDisposable
{
    //TODO : Evolutions
    // voir pour le system de commit et de pragma de sqlite
    // conserver le fichie même pour pouvoir reconnecter sans repasser le ficheir
    // Securiser mot de passe avec securestring et SQLitePCLRaw.bundle_e_sqlcipher
    // Permettre la lecture seul du fichier en option.
    
    //TODO : get last insert id : SqliteReadResult lastrowResult = FFBdd.Read("SELECT last_insert_rowid()") dans le retour de la requete ??;
    

    private SqliteConnection? _connection = null;
    private readonly SQLiteHistory _history = new();


    /// <summary>
    /// Obtient l'instance actuelle de la connexion SQLite.
    /// </summary>
    protected SqliteConnection? Connection => _connection;



    /// <summary>
    /// Obtient le chemin complet du fichier de base de données actuel.
    /// </summary>
    public string File => _connection?.DataSource ?? string.Empty;
    /// <summary>
    /// Indique si la connexion à la base de données est actuellement ouverte.
    /// </summary>
    public bool IsConnected => _connection?.State == ConnectionState.Open;
    /// <summary>
    /// Obtient l'état actuel de la connexion (Open, Closed, etc.).
    /// </summary>
    public ConnectionState State => _connection?.State ?? ConnectionState.Closed;
    /// <summary>
    /// Obtient l'historique des opérations et des erreurs.
    /// </summary>
    public SQLiteHistory History => _history;




    /// <summary>
    /// Logique interne pour établir une connexion SQLite. 
    /// Gère la création du répertoire et détecte si le fichier doit être créé.
    /// </summary>
    /// <param name="file">Le chemin complet vers le fichier de base de données.</param>
    /// <param name="emptyCreated">Indique en sortie si un nouveau fichier vide va être initialisé.</param>
    /// <param name="password">Le mot de passe optionnel pour déchiffrer la base de données (si chiffrée).</param>
    /// <returns><c>true</c> si la connexion est établie avec succès ; sinon, <c>false</c>.</returns>
    protected virtual bool TryConnectInternal(string file, out bool emptyCreated, string? password = null)
    {
        emptyCreated = false;
        if (string.IsNullOrWhiteSpace(file)) return OnError("Le chemin du fichier est vide.");

        try
        {
            EnsureDirectoryExists(file);

            if (!System.IO.File.Exists(file))
            {
                OnError($"Le fichier '{file}' est introuvable => création d'une base vide");
                emptyCreated = true;
            }

            return EstablishConnection(file, password);
        }
        catch (SqliteException ex)
        {
            Dbug.FromException(ex);
            emptyCreated = false;
            return OnSqliteException(ex, file);
        }
        catch (Exception ex)
        {
            Dbug.FromException(ex);
            emptyCreated = false;
            return OnError($"Erreur lors de l'ouverture : {file}", ex);
        }
    }

    /// <summary>
    /// Enregistre une exeption de type sqlite dans l'historique et déclenche le log interne
    /// </summary>
    /// <param name="ex">Exception sqlite</param>
    /// <param name="file">Fichier de la base de donnée</param>
    /// <returns></returns>
    private bool OnSqliteException(SqliteException ex, string file)
    {
        string error = ex.SqliteErrorCode switch
        {
            11 => $"BDD corrompue : {file}",
            26 => "Mot de passe incorrect ou fichier non SQLite.",
            _ => ex.Message
        };
        return OnError($"Erreur SQLite (Code: {ex.SqliteErrorCode}) : {error}", ex);
    }

    /// <summary>
    /// S'assure que le répertoire parent du fichier spécifié existe sur le disque.
    /// </summary>
    /// <param name="file">Le chemin du fichier dont il faut vérifier le dossier.</param>
    private void EnsureDirectoryExists(string file)
    {
        string? directory = Path.GetDirectoryName(file);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            Directory.CreateDirectory(directory);
    }

    /// <summary>
    /// Gère l'instanciation technique et l'ouverture de la connexion SQLite.
    /// Réutilise la connexion existante si elle cible déjà le même fichier.
    /// </summary>
    /// <param name="file">Le chemin du fichier de base de données.</param>
    /// <param name="password">Le mot de passe optionnel pour déchiffrer la base de données (si chiffrée).</param>
    /// <returns><c>true</c> si la connexion est ouverte et valide.</returns>
    private bool EstablishConnection(string file, string? password = null)
    {
        // Si on change de fichier OU si on change de mot de passe, on doit recréer la connexion
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = file,
            Mode = SqliteOpenMode.ReadWriteCreate // Garantit que SQLite sait qu'il peut créer
        };
        if (!string.IsNullOrEmpty(password))
            builder.Password = password;

        string newConnectionString = builder.ConnectionString;

        if (_connection?.ConnectionString == newConnectionString)
        {
            if (_connection.State != ConnectionState.Open) _connection.Open();
            return true;
        }

        CloseAll();
        _connection = new SqliteConnection(newConnectionString);
        _connection.Open();

        NotifyConnectionProperties();
        return IsConnected;
    }

    /// <summary>
    /// Tente de créer le fichier (si nécessaire) et d'établir la connexion.
    /// </summary>
    /// <param name="file">Le chemin du fichier de base de données.</param>
    /// <param name="password">Le mot de passe optionnel pour déchiffrer la base de données (si chiffrée).</param>
    /// <returns><c>true</c> si la connexion est établie.</returns>
    public bool TryCreateAndConnect(string file, string? password = null)
        => TryCreateAndConnect(file, out _, password);

    /// <summary>
    /// Tente de créer le fichier (si nécessaire) et d'établir la connexion.
    /// </summary>
    /// <param name="file">Le chemin du fichier de base de données.</param>
    /// <param name="emptyCreated">Indique en sortie si un nouveau fichier vide a été créé.</param>
    /// <param name="password">Le mot de passe optionnel pour déchiffrer la base de données (si chiffrée).</param>
    /// <returns><c>true</c> si la connexion est établie.</returns>
    public bool TryCreateAndConnect(string file, out bool emptyCreated, string? password = null)
        => TryConnectInternal(file, out emptyCreated, password);


    /// <summary>
    /// Tente de se connecter à une base de données existante. 
    /// Échoue si le fichier est introuvable.
    /// </summary>
    /// <param name="file">Le chemin du fichier de base de données.</param>
    /// <param name="password">Le mot de passe optionnel pour déchiffrer la base de données (si chiffrée).</param>
    /// <returns><c>true</c> si le fichier existe et que la connexion est réussie ; sinon, <c>false</c>.</returns>
    public bool TryConnectWithoutCreate(string file, string? password = null)
    {
        if (!System.IO.File.Exists(file))
            return OnError($"Connexion impossible : le fichier '{file}' n'existe pas.");

        return TryConnectInternal(file, out _, password);
    }



    /// <summary>
    /// Exécute une commande SQLite et détermine automatiquement le mode d'exécution (Lecture ou Écriture).
    /// </summary>
    /// <param name="command">La commande SQLite contenant le SQL et les paramètres à exécuter.</param>
    /// <returns>
    /// Une instance de <see cref="SqliteReadResult"/> si la commande est un SELECT/WITH, 
    /// ou une instance de <see cref="SqliteWriteResult"/> pour les autres types de commandes (INSERT, UPDATE, etc.).
    /// En cas d'exception, un <see cref="SqliteWriteResult"/> contenant l'erreur est retourné.
    /// </returns>
    /// <remarks>
    /// Cette méthode utilise l'extension <c>IsQuery</c> pour aiguiller l'exécution vers <c>ExecuteReader</c> ou <c>ExecuteNonQuery</c>.
    /// Si un résultat de lecture est retourné, il incombe à l'appelant de fermer le <see cref="SqliteDataReader"/> associé.
    /// </remarks>
    public SqliteRwResult ExecuteAuto(SqliteCommand command)
    {
        var watch = Stopwatch.StartNew();
        command.Connection ??= _connection;
        string sqlText = command.GetQueryText();

        try
        {
            SqliteRwResult result = command.IsQuery()
                ? ExecuteReaderInternal(command, sqlText, watch)
                : ExecuteNonQueryInternal(command, sqlText, watch);

            History.AddHistory(sqlText, result.IsSuccess, watch.ElapsedMilliseconds);
            return result;
        }
        catch (Exception ex)
        {
            Dbug.FromException(sqlText, ex);
            History.AddHistory(sqlText + $": {ex.Message} - {ex.StackTrace}", false, watch.ElapsedMilliseconds);
            return HandleExecutionError(sqlText, ex, watch);
        }
    }

    /// <summary>
    /// Exécute une requete SQLite et détermine automatiquement le mode d'exécution (Lecture ou Écriture).
    /// </summary>
    /// <param name="query"> Requete sqlite à executer</param>
    /// <returns>
    /// Une instance de <see cref="SqliteReadResult"/> si la commande est un SELECT/WITH, 
    /// ou une instance de <see cref="SqliteWriteResult"/> pour les autres types de commandes (INSERT, UPDATE, etc.).
    /// En cas d'exception, un <see cref="SqliteWriteResult"/> contenant l'erreur est retourné.
    /// </returns>
    /// <remarks>
    /// Cette méthode utilise l'extension <c>IsQuery</c> pour aiguiller l'exécution vers <c>ExecuteReader</c> ou <c>ExecuteNonQuery</c>.
    /// Si un résultat de lecture est retourné, il incombe à l'appelant de fermer le <see cref="SqliteDataReader"/> associé.
    /// </remarks>
    public SqliteRwResult ExecuteAuto(string query)
    {
        SqliteCommand command = new(query, _connection);
        return ExecuteAuto(command);
    }


    /// <summary>
    /// Exécute une commande de lecture (SELECT) et encapsule le résultat.
    /// </summary>
    private static SqliteReadResult ExecuteReaderInternal(SqliteCommand command, string sql, Stopwatch watch)
    {
        var reader = command.ExecuteReader();
        watch.Stop();
        return new SqliteReadResult
        {
            Request = sql,
            Result = reader,
            Duration = watch.Elapsed
        };
    }

    /// <summary>
    /// Exécute une commande d'écriture (INSERT, UPDATE, DELETE) et encapsule le résultat.
    /// </summary>
    private static SqliteWriteResult ExecuteNonQueryInternal(SqliteCommand command, string sql, Stopwatch watch)
    {
        int rows = command.ExecuteNonQuery();
        watch.Stop();
        return new SqliteWriteResult
        {
            Request = sql,
            Result = rows,
            Duration = watch.Elapsed
        };
    }

    /// <summary>
    /// Gère les exceptions survenant lors de l'exécution d'une commande.
    /// </summary>
    private SqliteWriteResult HandleExecutionError(string sql, Exception ex, Stopwatch watch)
    {
        watch.Stop();
        OnError(sql, ex);
        return new SqliteWriteResult
        {
            Request = sql,
            Error = ex,
            Duration = watch.Elapsed
        };
    }


    /// <summary>
    /// Ferme la connexion active sans libérer les ressources système ni vider l'historique.
    /// </summary>
    public void CloseConnection()
    {
        if (_connection is null)
            return;

        _connection.Close();
        NotifyConnectionProperties();
    }

    /// <summary>
    /// Ferme la connexion, libère les ressources SQL et réinitialise l'historique des logs.
    /// </summary>
    public void CloseAll()
    {
        if (_connection == null) return;

        if (_connection.State != ConnectionState.Closed)
            _connection.Close();
        _connection.Dispose();
        _connection = null; // Évite l'ObjectDisposedException plus tard

        History.Clear();
        NotifyConnectionProperties();
    }

    /// <summary>
    /// Enregistre une erreur dans l'historique et déclenche le mécanisme de log interne.
    /// </summary>
    /// <param name="message">Message d'erreur descriptif.</param>
    /// <param name="ex">Exception source optionnelle.</param>
    protected bool OnError(string message, Exception? ex = null)
    {
        _history.AddError(new Exception(message, ex).ToString());
        return false;
    }

    /// <summary>
    /// Vérifie si une table contient toutes les colonnes attendues.
    /// </summary>
    /// <param name="connection">La connexion SQLite ouverte à utiliser pour la vérification.</param>
    /// <param name="tableName">Le nom de la table à inspecter.</param>
    /// <param name="expectedColumns">La liste des noms de colonnes dont la présence est requise.</param>
    /// <returns>
    /// <c>true</c> si toutes les colonnes spécifiées existent dans la table ; 
    /// <c>false</c> si au moins une colonne est manquante.
    /// </returns>
    /// <remarks>
    /// Cette méthode utilise la commande <c>PRAGMA table_info</c> pour récupérer les métadonnées de la table.
    /// La comparaison des noms de colonnes est sensible à la casse selon la configuration SQLite.
    /// </remarks>
    public static bool CheckTableSchema(SqliteConnection connection, string tableName, string[] expectedColumns)
    {
        List<string> existingColumns = [];

        var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info({tableName});";

        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
                existingColumns.Add(reader.GetString(1));
        }

        return expectedColumns.All(c => existingColumns.Contains(c));
    }

    /// <summary>
    /// Notifie l'UI des changements sur les propriétés liées à la connexion
    /// </summary>
    private void NotifyConnectionProperties()
    {
        this.RaisePropertyChanged(nameof(State));
        this.RaisePropertyChanged(nameof(IsConnected));
        this.RaisePropertyChanged(nameof(File));
    }

    /// <summary>
    /// Libère les ressources managées (la connexion SQLite).
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Procède à la libération des ressources.
    /// </summary>
    /// <param name="disposing">True pour libérer les ressources managées et non managées.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
            CloseAll();
    }



    /*En
C# (notamment avec .NET et ADO.NET), la gestion des connexions est très optimisée grâce à un système de pooling automatique.
Contrairement à d'autres langages, vous ne devez pas essayer de garder une connexion ouverte manuellement pendant toute la durée de vie de l'application. Voici la règle d'or en C# : Ouvrez le plus tard possible, fermez le plus tôt possible.
Pourquoi cette approche ?
Le framework .NET gère lui-même un pool de connexions en arrière-plan. Quand vous appelez .Close() ou .Dispose(), la connexion physique n'est pas réellement coupée ; elle est simplement remise dans un "réservoir" pour être réutilisée instantanément par le prochain appel.
La syntaxe recommandée
Utilisez impérativement l'instruction using. Elle garantit que la connexion est "fermée" (rendue au pool) dès que le bloc de code est terminé, même si une erreur survient :
csharp

// Le "using" assure la libération automatique des ressources
using (var connection = new SqlConnection(votreChaineDeConnexion))
{
    connection.Open();
    // Exécutez vos requêtes ici...
} 
// Ici, la connexion est rendue au pool, prête pour la suite.

Utilisez le code avec précaution.
Avantages pour votre projet local :

    Fiabilité : Vous évitez les erreurs de type "Connection leak" (fuite de connexion) qui finissent par bloquer la base de données.
    Performance : Le pooling rend l'ouverture d'une "nouvelle" connexion quasi instantanée (quelques millisecondes).
    Propreté : Votre code est plus robuste face aux crashs réseau ou aux timeouts.

Pour vous aider à mettre cela en place proprement, pourriez-vous préciser :

    Quel type de base de données utilisez-vous (SQL Server, SQLite, MySQL...) ?
    Utilisez-vous un outil pour simplifier les requêtes, comme Entity Framework Core ou Dapper, ou faites-vous tout à la main avec SqlCommand ?*/
}
