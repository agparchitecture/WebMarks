using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Reflection;

using Microsoft.Data.Sqlite;

namespace WebMarks.Core.SQLite;

static class DataReaderMapperCache
{
    internal static readonly ConcurrentDictionary<Type, PropertyInfo[]> PropertiesCache = new();
}

static class DataReaderMapperCache_EVO
{
    internal static readonly ConcurrentDictionary<Type, Dictionary<string, PropertyInfo>> PropertyMapCache = new();
}


/// <summary>
/// Fournit un ensemble de méthodes d’extension facilitant la manipulation
/// des objets SQLite tels que <see cref="SqliteCommand"/> et <see cref="SqliteDataReader"/>.
/// </summary>
/// <remarks>
/// Ces méthodes visent à simplifier l’écriture de code d’accès aux données,
/// notamment pour la lecture sécurisée des colonnes et le débogage des requêtes SQL.
/// </remarks>
public static class SqliteExtensions
{
    #region COMMAND

    /// <summary>
    /// Détermine si la commande SQL est une requête de lecture (Query) ou une commande d'écriture/modification.
    /// </summary>
    /// <param name="command">La commande SQLite à analyser.</param>
    /// <returns>
    /// <c>true</c> si la commande commence par <c>SELECT</c> ou <c>WITH</c> (indiquant un retour de données) ; 
    /// sinon, <c>false</c>.
    /// </returns>
    public static bool IsQuery(this SqliteCommand command)
    {
        string sql = command.CommandText.TrimStart().ToUpper();
        return sql.StartsWith("SELECT") || sql.StartsWith("WITH");
    }

    /// <summary>
    /// Génère une représentation textuelle de la requête SQL en remplaçant les paramètres
    /// par leurs valeurs réelles.
    /// </summary>
    /// <remarks>
    /// Méthode utile principalement pour le débogage ou le logging.
    /// <para>
    /// Cette opération simule l’injection des paramètres dans la requête et ne reflète
    /// pas nécessairement exactement l’exécution interne du moteur SQLite.
    /// </para>
    /// </remarks>
    /// <param name="command">La commande SQLite contenant le texte et les paramètres.</param>
    /// <returns>
    /// La chaîne SQL complète avec les valeurs intégrées, ou <see cref="string.Empty"/>
    /// si la commande est <c>null</c>.
    /// </returns>
    public static string GetQueryText(this SqliteCommand command)
    {
        if (command is null) return string.Empty;

        if (command.Parameters.Count == 0)
            return command.CommandText;

        string query = command.CommandText;
        foreach (SqliteParameter param in command.Parameters)
        {
            var val = param.Value;
            string formattedValue = val switch
            {
                null or DBNull => "NULL",
                string s => $"'{s.Replace("'", "''")}'",
                DateTime d => $"'{d:yyyy-MM-dd HH:mm:ss}'",
                bool b => b ? "1" : "0",
                _ => val.ToString() ?? ""
            };

            query = query.Replace(param.ParameterName, formattedValue);
        }

        return query;
    }

    #endregion


    #region DATAREADER

    /// <summary>
    /// Tente de récupérer l’index d’une colonne dans un <see cref="IDataReader"/>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="name">Le nom de la colonne recherchée.</param>
    /// <param name="columnid">
    /// Lorsque la méthode retourne <c>true</c>, contient l’index de la colonne.
    /// </param>
    /// <returns>
    /// <c>true</c> si la colonne existe ; sinon <c>false</c>.
    /// </returns>
    public static bool TryColumnExist(this IDataReader reader, string name, out int columnid)
    {
        columnid = reader.GetOrdinal(name);
        return columnid >= 0;
    }



    // --- STRING

    /// <summary>
    /// Lit une valeur de type <see cref="string"/> à partir d’un index de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="colIndex">L’index de la colonne.</param>
    /// <param name="defaultValue">La valeur par défaut retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur de la colonne ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static string GetStringSafe(this IDataReader reader, int colIndex, string defaultValue = "")
        => !reader.IsDBNull(colIndex) ? reader.GetString(colIndex) : defaultValue;

    /// <summary>
    /// Lit une valeur <see cref="string"/> à partir du nom de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="indexName">Le nom de la colonne.</param>
    /// <returns>
    /// La valeur de la colonne ou une chaîne vide si la valeur est <c>NULL</c>.
    /// </returns>
    public static string GetStringSafe(this IDataReader reader, string indexName)
        => GetStringSafe(reader, reader.GetOrdinal(indexName));

    /// <summary>
    /// Lit une valeur <see cref="string"/> à partir du nom de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="indexName">Le nom de la colonne.</param>
    /// <param name="defaultValue">La valeur par défaut retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur de la colonne ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static string GetStringSafe(this IDataReader reader, string indexName, string defaultValue)
        => GetStringSafe(reader, reader.GetOrdinal(indexName), defaultValue);

    // --- INT

    /// <summary>
    /// Lit une valeur <see cref="int"/> à partir d’un index de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="colIndex">L’index de la colonne.</param>
    /// <returns>
    /// La valeur de la colonne ou <c>0</c> si la valeur est <c>NULL</c>.
    /// </returns>
    public static int GetIntSafe(this IDataReader reader, int colIndex)
        => GetIntSafe(reader, colIndex, default);

    /// <summary>
    /// Lit une valeur <see cref="int"/> à partir d’un index de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="colIndex">L’index de la colonne.</param>
    /// <param name="defaultValue">La valeur par défaut retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur de la colonne ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static int GetIntSafe(this IDataReader reader, int colIndex, int defaultValue = default)
        => !reader.IsDBNull(colIndex) ? reader.GetInt32(colIndex) : defaultValue;

    /// <summary>
    /// Lit une valeur <see cref="int"/> à partir du nom de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="indexName">Le nom de la colonne.</param>
    /// <returns>
    /// La valeur de la colonne ou <c>0</c> si la valeur est <c>NULL</c>.
    /// </returns>
    public static int GetIntSafe(this IDataReader reader, string indexName)
        => GetIntSafe(reader, reader.GetOrdinal(indexName));

    /// <summary>
    /// Lit une valeur <see cref="int"/> à partir du nom de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="indexName">Le nom de la colonne.</param>
    /// <param name="defaultValue">La valeur par défaut retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur de la colonne ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static int GetIntSafe(this IDataReader reader, string indexName, int defaultValue)
        => GetIntSafe(reader, reader.GetOrdinal(indexName), defaultValue);

    // --- LONG

    /// <summary>
    /// Lit une valeur de type <see cref="long"/> à partir d’un index de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="colIndex">L’index de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur de la colonne ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static long GetLongSafe(this IDataReader reader, int colIndex, long defaultValue = default)
        => !reader.IsDBNull(colIndex) ? reader.GetInt64(colIndex) : defaultValue;

    /// <summary>
    /// Lit une valeur <see cref="long"/> à partir du nom de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="indexName">Le nom de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur de la colonne ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static long GetLongSafe(this IDataReader reader, string indexName, long defaultValue = default)
        => GetLongSafe(reader, reader.GetOrdinal(indexName), defaultValue);

    // --- DOUBLE

    /// <summary>
    /// Lit une valeur de type <see cref="double"/> à partir d’un index de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="colIndex">L’index de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur de la colonne ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static double GetDoubleSafe(this IDataReader reader, int colIndex, double defaultValue = default)
        => !reader.IsDBNull(colIndex) ? reader.GetDouble(colIndex) : defaultValue;

    /// <summary>
    /// Lit une valeur <see cref="double"/> à partir du nom de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="indexName">Le nom de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur de la colonne ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static double GetDoubleSafe(this IDataReader reader, string indexName, double defaultValue = default)
        => GetDoubleSafe(reader, reader.GetOrdinal(indexName), defaultValue);

    // --- DECIMAL

    /// <summary>
    /// Lit une valeur de type <see cref="decimal"/> à partir d’un index de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="colIndex">L’index de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur de la colonne ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static decimal GetDecimalSafe(this IDataReader reader, int colIndex, decimal defaultValue = default)
    {
        if (reader.IsDBNull(colIndex))
            return defaultValue;

        return Convert.ToDecimal(reader.GetValue(colIndex));
    }

    /// <summary>
    /// Lit une valeur <see cref="decimal"/> à partir du nom de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="indexName">Le nom de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur de la colonne ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static decimal GetDecimalSafe(this IDataReader reader, string indexName, decimal defaultValue = default)
        => GetDecimalSafe(reader, reader.GetOrdinal(indexName), defaultValue);

    // --- ENUM

    /// <summary>
    /// Lit une valeur d’énumération à partir d’un index de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <typeparam name="TEnum">Type de l'énumération.</typeparam>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="colIndex">L’index de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur de l’énumération convertie ou <paramref name="defaultValue"/> si la conversion échoue.
    /// </returns>
    public static TEnum GetEnumSafe<TEnum>(this IDataReader reader, int colIndex, TEnum defaultValue = default)
        where TEnum : struct, Enum
    {
        if (reader.IsDBNull(colIndex))
            return defaultValue;

        var value = reader.GetValue(colIndex);

        if (value is int i)
            return (TEnum)Enum.ToObject(typeof(TEnum), i);

        if (Enum.TryParse(value.ToString(), true, out TEnum result))
            return result;

        return defaultValue;
    }

    /// <summary>
    /// Lit une valeur d’énumération à partir du nom de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <typeparam name="TEnum">Type de l'énumération.</typeparam>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="indexName">Le nom de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur de l’énumération convertie ou <paramref name="defaultValue"/> si la conversion échoue.
    /// </returns>
    public static TEnum GetEnumSafe<TEnum>(this IDataReader reader, string indexName, TEnum defaultValue = default)
        where TEnum : struct, Enum
        => GetEnumSafe(reader, reader.GetOrdinal(indexName), defaultValue);

    // --- NULLABLE

    /// <summary>
    /// Lit une valeur nullable à partir d’un index de colonne.
    /// </summary>
    /// <typeparam name="T">Type de la valeur.</typeparam>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="colIndex">L’index de la colonne.</param>
    /// <returns>
    /// La valeur convertie ou <c>null</c> si la colonne contient <c>NULL</c>.
    /// </returns>
    public static T? GetNullable<T>(this IDataReader reader, int colIndex)
        where T : struct
    {
        if (reader.IsDBNull(colIndex))
            return null;

        return (T)Convert.ChangeType(reader.GetValue(colIndex), typeof(T));
    }

    /// <summary>
    /// Lit une valeur nullable à partir du nom de colonne.
    /// </summary>
    /// <typeparam name="T">Type de la valeur.</typeparam>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="indexName">Le nom de la colonne.</param>
    /// <returns>
    /// La valeur convertie ou <c>null</c> si la colonne contient <c>NULL</c>.
    /// </returns>
    public static T? GetNullable<T>(this IDataReader reader, string indexName)
        where T : struct
        => GetNullable<T>(reader, reader.GetOrdinal(indexName));

    // --- BOOL

    /// <summary>
    /// Lit une valeur de type <see cref="bool"/> à partir d’un index de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <remarks>
    /// SQLite ne possède pas de type booléen natif.
    /// Les valeurs sont généralement stockées sous forme d'entier
    /// (<c>0</c> pour <c>false</c>, <c>1</c> pour <c>true</c>).
    /// </remarks>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="colIndex">L’index de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// <c>true</c> si la valeur est différente de 0 ; sinon <c>false</c>.
    /// </returns>
    public static bool GetBoolSafe(this IDataReader reader, int colIndex, bool defaultValue = default)
    {
        if (reader.IsDBNull(colIndex))
            return defaultValue;

        return reader.GetInt32(colIndex) != 0;
    }

    /// <summary>
    /// Lit une valeur <see cref="bool"/> à partir du nom de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="indexName">Le nom de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur booléenne de la colonne ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static bool GetBoolSafe(this IDataReader reader, string indexName, bool defaultValue = default)
        => GetBoolSafe(reader, reader.GetOrdinal(indexName), defaultValue);

    // --- DATE

    /// <summary>
    /// Lit une valeur de date/heure à partir du nom de colonne en gérant les valeurs <c>NULL</c>.
    /// </summary>
    /// <remarks>
    /// Implémentation actuelle basée sur une valeur entière (timestamp ou format spécifique).
    /// Peut être adaptée selon le format de stockage SQLite utilisé.
    /// </remarks>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="indexName">Le nom de la colonne.</param>
    /// <param name="defaultValue">La valeur par défaut retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La valeur convertie ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static int GetDateTimeSafe(this IDataReader reader, string indexName, int defaultValue = default)
        => GetIntSafe(reader, reader.GetOrdinal(indexName), defaultValue);

    /// <summary>
    /// Lit une valeur <see cref="DateTime"/> à partir d’un index de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <remarks>
    /// SQLite ne possède pas de type date natif.
    /// Les dates sont généralement stockées sous forme :
    /// <list type="bullet">
    /// <item><description>de texte (<c>yyyy-MM-dd HH:mm:ss</c>)</description></item>
    /// <item><description>d'entier (timestamp Unix)</description></item>
    /// </list>
    /// Cette méthode tente automatiquement la conversion.
    /// </remarks>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="colIndex">L’index de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La date convertie ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static DateTime GetDateTimeSafe(this IDataReader reader, int colIndex, DateTime defaultValue = default)
    {
        if (reader.IsDBNull(colIndex))
            return defaultValue;

        var value = reader.GetValue(colIndex);

        if (value is DateTime dt)
            return dt;

        if (value is long l)
            return DateTimeOffset.FromUnixTimeSeconds(l).DateTime;

        if (DateTime.TryParse(value.ToString(), out dt))
            return dt;

        return defaultValue;
    }

    /// <summary>
    /// Lit une valeur <see cref="DateTime"/> à partir du nom de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="indexName">Le nom de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// La date convertie ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>.
    /// </returns>
    public static DateTime GetDateTimeSafe(this IDataReader reader, string indexName, DateTime defaultValue = default)
        => GetDateTimeSafe(reader, reader.GetOrdinal(indexName), defaultValue);

    // --- GUID

    /// <summary>
    /// Lit une valeur <see cref="Guid"/> à partir d’un index de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <remarks>
    /// Les GUID sont généralement stockés dans SQLite sous forme de chaîne texte.
    /// </remarks>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="colIndex">L’index de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// Le <see cref="Guid"/> converti ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>
    /// ou si la conversion échoue.
    /// </returns>
    public static Guid GetGuidSafe(this IDataReader reader, int colIndex, Guid defaultValue = default)
    {
        if (reader.IsDBNull(colIndex))
            return defaultValue;

        var value = reader.GetValue(colIndex);

        if (value is Guid g)
            return g;

        if (Guid.TryParse(value.ToString(), out g))
            return g;

        return defaultValue;
    }

    /// <summary>
    /// Lit une valeur <see cref="Guid"/> à partir du nom de colonne
    /// en gérant automatiquement les valeurs <c>NULL</c>.
    /// </summary>
    /// <param name="reader">Le lecteur de données.</param>
    /// <param name="indexName">Le nom de la colonne.</param>
    /// <param name="defaultValue">La valeur retournée si la colonne contient <c>NULL</c>.</param>
    /// <returns>
    /// Le <see cref="Guid"/> converti ou <paramref name="defaultValue"/> si la valeur est <c>NULL</c>
    /// ou si la conversion échoue.
    /// </returns>
    public static Guid GetGuidSafe(this IDataReader reader, string indexName, Guid defaultValue = default)
        => GetGuidSafe(reader, reader.GetOrdinal(indexName), defaultValue);

    #endregion


}
