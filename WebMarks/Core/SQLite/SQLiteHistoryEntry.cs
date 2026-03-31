using System;
using Microsoft.Data.Sqlite;


namespace WebMarks.Core.SQLite;

/// <summary>
/// Représente une entrée individuelle dans l'historique des requêtes.
/// </summary>
/// <param name="Query">Le texte de la requête SQL exécutée.</param>
/// <param name="Success">Indique si l'exécution a réussi.</param>
/// <param name="DurationSeconds">Durée de l'exécution en milliseconde.</param>
/// <param name="Timestamp">Heure de l'exécution.</param>
public record SQLiteHistoryEntry(string Query, bool Success, double DurationSeconds, DateTime Timestamp)
{
    /// <summary>
    /// Initialise une nouvelle instance de <see cref="SQLiteHistoryEntry"/> à partir d'une commande SQLite.
    /// </summary>
    /// <param name="command">La commande SQLite contenant le texte de la requête et ses paramètres.</param>
    /// <param name="success">Indique si l'exécution de la commande a réussi.</param>
    /// <param name="durationMs">La durée d'exécution mesurée en millisecondes.</param>
    /// <remarks>
    /// Ce constructeur utilise <c>DateTime.Now</c> pour marquer le moment de l'enregistrement.
    /// </remarks>
    public SQLiteHistoryEntry(SqliteCommand command, bool success, long durationMs)
    : this(command.GetQueryText(), success, (double)durationMs, DateTime.Now)
    { }

}
