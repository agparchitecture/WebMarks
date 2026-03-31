using System;
using Microsoft.Data.Sqlite;
using WebMarks.Core.SQLite;


namespace WebMarks.Services.Managers.FFox;

public class FFoxDb : Sqlite
{
    internal SqliteCommand CreateCommand(string query)
        => new(query, Connection);


    internal object? Read(string req, Func<SqliteDataReader, object?> toList)
    {
        // On vérifie que la connexion est bien ouverte
        if (Connection?.State != System.Data.ConnectionState.Open)
            return null;

        try
        {
            using (var command = new SqliteCommand(req, Connection))
            {
                // ExecuteReader retourne un flux de données (forward-only)
                using var reader = command.ExecuteReader();
                // On délègue la lecture et le mapping au callback 'toList'
                // Note : le callback doit boucler sur reader.Read() s'il y a plusieurs lignes
                return toList(reader);
            }
        }
        catch (Exception ex)
        {
            OnError($"Erreur lors de la lecture SQL : {ex.Message}", ex);
            return null;
        }
    }


    internal SqliteReadResult Read(string req) //where T : llow Reference, Struct
    {
        SqliteCommand command = new(req, Connection);
        SqliteReadResult? obj = ExecuteAuto(command) as SqliteReadResult;

        return obj ?? new();
    }


    internal SqliteWriteResult Write(string req)
    {
        SqliteCommand command = new(req, Connection);
        SqliteWriteResult? obj = ExecuteAuto(command) as SqliteWriteResult;

        return obj ?? new();
    }




    internal SqliteWriteResult Write(SqliteCommand command)
    {
        command.Connection ??= Connection;
        SqliteWriteResult? obj = ExecuteAuto(command) as SqliteWriteResult;

        return obj ?? new();
    }
}

