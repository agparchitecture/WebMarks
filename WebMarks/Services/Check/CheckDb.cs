using System;
using System.IO;
using Microsoft.Data.Sqlite;
using WebMarks.Core.SQLite;

using static WebMarks.Services.Check.CheckQuery;


namespace WebMarks.Services.Check;


/// <summary>
/// Gère les opérations de base de données SQLite pour le service de vérification.
/// Hérite de la classe de base <see cref="Sqlite"/>.
/// </summary>
internal sealed class CheckDb : Sqlite
{

    /// <summary>
    /// Nom par défaut du fichier de base de données.
    /// </summary>
    public const string DEFAULTFILENAME = "BddCheck.sqlite";

    /// <summary>
    /// Chemin complet par défaut vers le fichier de base de données, basé sur le répertoire d'exécution.
    /// </summary>
    public static readonly string DefaultFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DEFAULTFILENAME);


    //FIXME : rendre la connection en private et la supprimer de la class
    SqliteConnection? _connection => Connection;
    public SqliteConnection? Connect => _connection;


    /// <summary>
    /// Tente d'établir une connexion à la base de données et initialise le schéma si nécessaire.
    /// </summary>
    /// <param name="filePath">Le chemin du fichier de base de données. Si vide, utilise <see cref="DefaultFilePath"/>.</param>
    /// <returns>
    /// <c>true</c> si la connexion est établie et que le schéma est valide ; sinon, <c>false</c>.
    /// </returns>
    /// <remarks>
    /// Cette méthode gère la création automatique du fichier, l'application du script de création 
    /// des tables et la validation des colonnes existantes.
    /// </remarks>
    public bool TryConnect(string filePath = "")
    {
        if (string.IsNullOrWhiteSpace(filePath))
            filePath = DefaultFilePath;

        // 1. Connexion initiale (création du fichier si absent)
        bool connected = TryCreateAndConnect(filePath, out bool emptyCreated);

        if (!connected || Connection is null)
            return false;

        // 2. Initialisation si la base est neuve ou si la table manque
        if (emptyCreated)
        {
            var result = ExecuteAuto(CreateTable);
            ExecuteAuto(CreateIndexUrl);

            if (!result.IsSuccess)
                return OnError($"La table {DEFAULTTABLENAME} n'a pas pu être créée : {result.Error}");

            return IsConnected;
        }

        if (!TableExist()) //On ne crée pas ni mets à jour la db car on ne sait pas comment elle est structurée
            return OnError($"La table {DEFAULTTABLENAME} n'existe pas"); //EVO : Eventuellement un fall back vers un nouveau ficheir de données

        // 3. Validation de l'intégrité du schéma (colonnes attendues)
        if (!CheckTableSchema(Connection, DEFAULTTABLENAME, Columns.All))
        {
            CloseAll();
            return OnError($"Le schéma de la table {DEFAULTTABLENAME} est invalide ou corrompu.");
        }

        return IsConnected;
    }



    // --- TOOLS

    /// <summary>
    /// Vérifie si la table spécifique existe dans la base de données via une exécution scalaire.
    /// </summary>
    /// <returns><c>true</c> si la table existe.</returns>
    private bool TableExist()
    {
        // Utilisation d'un Count ou d'un résultat scalaire plus léger qu'un ReadResult complet
        var result = ExecuteAuto(ExistTable);

        if (result is SqliteReadResult read)
            return read.IsSuccess && read.Result != null && read.Result.HasRows;

        // Si ExecuteAuto peut retourner un type simple (Object), on vérifie la valeur
        return result.IsSuccess;
    }

    /// <summary>
    /// Supprime et recrée la table pour remettre l'indexation à zéro pour la clef primaire.
    /// </summary>
    /// <returns><c>true</c> si la purge et la recréation ont réussi ; sinon, <c>false</c>.</returns>
    public bool PurgeAll()
    {
        // On ne recrée la table que si la suppression a fonctionné
        if (DeleteTable())
        {
            var result = ExecuteAuto(CreateTable);
            if (result.IsSuccess)
            {
                ExecuteAuto(CreateIndexUrl);
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Drop Checks table
    /// </summary>
    /// <returns>true is succes</returns>
    public bool DeleteTable()
        => ExecuteAuto(DropTable).IsSuccess;

}
