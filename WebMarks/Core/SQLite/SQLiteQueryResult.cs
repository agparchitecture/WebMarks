using System;
using Microsoft.Data.Sqlite;


namespace WebMarks.Core.SQLite;

/// <summary>
/// Représente le résultat de base d'une opération de lecture ou d'écriture SQLite.
/// </summary>
public record SqliteRwResult
{
    /// <summary>
    /// Obtient la requête SQL qui a été exécutée.
    /// </summary>
    public string Request { get; init; } = string.Empty;

    /// <summary>
    /// Obtient la durée totale de l'exécution de l'opération.
    /// </summary>
    public TimeSpan Duration { get; init; } = TimeSpan.Zero;

    /// <summary>
    /// Obtient l'exception rencontrée lors de l'exécution, ou <c>null</c> si l'opération a réussi.
    /// </summary>
    public Exception? Error { get; init; } = null;

    /// <summary>
    /// Indique si l'opération s'est déroulée sans erreur.
    /// </summary>
    public bool IsSuccess => Error == null;

    /// <summary>
    /// Crée une instance de résultat d'écriture marquée en erreur avec l'exception spécifiée.
    /// </summary>
    /// <param name="exception">L'exception à encapsuler dans le résultat.</param>
    /// <returns>Une nouvelle instance de <see cref="SqliteWriteResult"/> contenant l'erreur.</returns>
    public static SqliteWriteResult ToErrorResult(Exception exception)
        => new()
        {
            Error = exception
        };

    /// <summary>
    /// Crée un résultat d'erreur pour n'importe quel type dérivé de SqliteRwResult.
    /// </summary>
    public static T ToError<T>(Exception exception, string request = "") where T : SqliteRwResult, new()
    {
        return new T
        {
            Error = exception,
            Request = request
        };
    }
}

/// <summary>
/// Représente le résultat d'une opération de lecture SQLite (Query).
/// </summary>
public sealed record SqliteReadResult : SqliteRwResult, IDisposable
{
    /// <summary>
    /// Obtient le lecteur de données résultant de la requête.
    /// </summary>
    public SqliteDataReader? Result { get; init; }

    /// <summary>
    /// Indique si la lecture est un succès (présence d'un Reader et absence d'erreur).
    /// </summary>
    public new bool IsSuccess => Result != null && Error == null;


    /// <summary>
    /// Implémentation de IDisposable.
    /// </summary>
    public void Dispose()
    {
        Result?.Dispose();
        GC.SuppressFinalize(this);
    }

}

/// <summary>
/// Représente le résultat d'une opération d'écriture SQLite (NonQuery).
/// </summary>
public sealed record SqliteWriteResult : SqliteRwResult
{
    /// <summary>
    /// Obtient le nombre de lignes affectées par l'opération, ou -1 en cas d'échec.
    /// </summary>
    public int Result { get; init; } = -1;

    /// <summary>
    /// Indique si l'écriture est un succès (nombre de lignes cohérent et absence d'erreur).
    /// </summary>
    public new bool IsSuccess => Result != -1 && Error == null;
}
