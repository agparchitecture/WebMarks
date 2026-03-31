using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Data;
using System.Reflection;

namespace WebMarks.Core.SQLite;

    public static class SQLiteMapper
    {
        
    /*
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public DateTime Created { get; set; }
    }

    Utilisation :

    var cmd = connection.CreateCommand();
    cmd.CommandText = "SELECT Id, Name, Created FROM Users";

    using var reader = cmd.ExecuteReader();

    var users = reader.MapToList<User>();
    */

    /// <summary>
    /// Convertit la ligne courante du <see cref="IDataReader"/> en une instance
    /// d'un objet du type spécifié.
    /// </summary>
    /// <typeparam name="T">Type de l'objet cible.</typeparam>
    /// <param name="reader">Le lecteur de données.</param>
    /// <returns>
    /// Une instance de <typeparamref name="T"/> remplie avec les valeurs de la ligne courante.
    /// </returns>
    /// <remarks>
    /// Les colonnes sont associées aux propriétés par leur nom.
    /// Les propriétés doivent être publiques et posséder un setter.
    /// Les colonnes inexistantes ou les valeurs <c>NULL</c> sont ignorées.
    /// </remarks>
    public static T MapTo<T>(this IDataReader reader) where T : new()
    {
        T obj = new();

        var props = typeof(T).GetProperties();

        for (int i = 0; i < reader.FieldCount; i++)
        {
            string colName = reader.GetName(i);

            var prop = Array.Find(props, p =>
                p.Name.Equals(colName, StringComparison.OrdinalIgnoreCase));

            if (prop == null || !prop.CanWrite)
                continue;

            if (reader.IsDBNull(i))
                continue;

            var value = reader.GetValue(i);

            try
            {
                var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                var safeValue = Convert.ChangeType(value, targetType);
                prop.SetValue(obj, safeValue);
            }
            catch
            {
                // ignore conversion error
            }
        }

        return obj;
    }

    /// <summary>
    /// Convertit la ligne courante d’un <see cref="IDataReader"/> en une instance
    /// d’un objet du type spécifié en utilisant un cache de réflexion.
    /// </summary>
    /// <typeparam name="T">Type de l'objet cible.</typeparam>
    /// <param name="reader">Le lecteur de données.</param>
    /// <returns>
    /// Une instance de <typeparamref name="T"/> remplie avec les valeurs de la ligne courante.
    /// </returns>
    /// <remarks>
    /// Les propriétés sont mises en cache afin d'améliorer les performances
    /// lors du mapping de nombreuses lignes.
    /// </remarks>
    public static T MapToCached<T>(this IDataReader reader) where T : new()
    {
        var obj = new T();

        var props = DataReaderMapperCache.PropertiesCache.GetOrAdd(
            typeof(T),
            t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
        );

        for (int i = 0; i < reader.FieldCount; i++)
        {
            var columnName = reader.GetName(i);

            foreach (var prop in props)
            {
                if (!prop.CanWrite)
                    continue;

                if (!prop.Name.Equals(columnName, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (reader.IsDBNull(i))
                    break;

                var value = reader.GetValue(i);

                try
                {
                    var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                    var safeValue = Convert.ChangeType(value, targetType);

                    prop.SetValue(obj, safeValue);
                }
                catch
                {
                    // ignore conversion error
                }

                break;
            }
        }

        return obj;
    }

    /// <summary>
    /// Convertit la ligne courante d’un <see cref="IDataReader"/> en une instance
    /// du type spécifié en utilisant un cache de correspondance colonnes/propriétés.
    /// </summary>
    /// <typeparam name="T">Type de l'objet cible.</typeparam>
    /// <param name="reader">Le lecteur de données.</param>
    /// <returns>
    /// Une instance de <typeparamref name="T"/> remplie avec les valeurs de la ligne courante.
    /// </returns>
    public static T MapToEVO<T>(this IDataReader reader) where T : new()
    {
        var obj = new T();

        var map = DataReaderMapperCache_EVO.PropertyMapCache.GetOrAdd(
            typeof(T),
            t =>
            {
                var dict = new Dictionary<string, PropertyInfo>(StringComparer.OrdinalIgnoreCase);

                foreach (var prop in t.GetProperties())
                    if (prop.CanWrite)
                        dict[prop.Name] = prop;

                return dict;
            });

        for (int i = 0; i < reader.FieldCount; i++)
        {
            var column = reader.GetName(i);

            if (!map.TryGetValue(column, out var prop))
                continue;

            if (reader.IsDBNull(i))
                continue;

            var value = reader.GetValue(i);

            try
            {
                var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                var safeValue = Convert.ChangeType(value, targetType);

                prop.SetValue(obj, safeValue);
            }
            catch
            {
            }
        }

        return obj;
    }

    /// <summary>
    /// Convertit toutes les lignes d’un <see cref="IDataReader"/> en une liste
    /// d’objets du type spécifié.
    /// </summary>
    /// <typeparam name="T">Type des objets à créer.</typeparam>
    /// <param name="reader">Le lecteur de données à parcourir.</param>
    /// <returns>
    /// Une liste d’objets <typeparamref name="T"/> remplis avec les valeurs
    /// des lignes du lecteur.
    /// </returns>
    /// <remarks>
    /// Cette méthode lit toutes les lignes restantes du lecteur et utilise
    /// <see cref="MapTo{T}(IDataReader)"/> pour convertir chaque ligne en objet.
    /// <para>
    /// Les colonnes sont associées aux propriétés de l'objet par leur nom.
    /// Les colonnes inexistantes ou les valeurs <c>NULL</c> sont ignorées.
    /// </para>
    /// </remarks>
    public static List<T> MapToList<T>(this IDataReader reader) where T : new()
    {
        List<T> list = [];

        while (reader.Read())
            list.Add(reader.MapTo<T>());

        return list;
    }

    /// <summary>
    /// Convertit toutes les lignes restantes d’un <see cref="IDataReader"/>
    /// en une liste d’objets du type spécifié.
    /// </summary>
    /// <typeparam name="T">Type des objets à créer.</typeparam>
    /// <param name="reader">Le lecteur de données.</param>
    /// <returns>
    /// Une liste d’objets <typeparamref name="T"/> correspondant aux lignes du résultat.
    /// </returns>
    public static List<T> MapToList_EVO<T>(this IDataReader reader) where T : new()
    {
        List<T> list = [];

        while (reader.Read())
            list.Add(reader.MapTo<T>());

        return list;
    }



    #region Query

    /// <summary>
    /// Exécute une requête SQL et retourne les résultats sous forme
    /// d’une liste d’objets du type spécifié.
    /// </summary>
    /// <typeparam name="T">Type des objets retournés.</typeparam>
    /// <param name="connection">La connexion à la base de données.</param>
    /// <param name="sql">La requête SQL à exécuter.</param>
    /// <param name="parameters">Les paramètres optionnels de la requête.</param>
    /// <returns>
    /// Une liste d’objets <typeparamref name="T"/> représentant les lignes retournées.
    /// </returns>
    /// <remarks>
    /// Chaque ligne du résultat est convertie en objet via
    /// <see cref="MapTo{T}(IDataReader)"/>.
    /// </remarks>
    public static List<T> Query<T>(this IDbConnection connection, string sql, params IDataParameter[] parameters)
        where T : new()
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;

        if (parameters != null)
            foreach (var p in parameters)
                cmd.Parameters.Add(p);

        using var reader = cmd.ExecuteReader();

        return reader.MapToList<T>();
    }

    /// <summary>
    /// Exécute une requête SQL et retourne la première ligne du résultat
    /// convertie en objet.
    /// </summary>
    /// <typeparam name="T">Type de l’objet retourné.</typeparam>
    /// <param name="connection">La connexion à la base de données.</param>
    /// <param name="sql">La requête SQL à exécuter.</param>
    /// <param name="parameters">Les paramètres optionnels de la requête.</param>
    /// <returns>
    /// Une instance de <typeparamref name="T"/> correspondant à la première ligne
    /// du résultat, ou <c>default</c> si aucune ligne n'est retournée.
    /// </returns>
    /// <remarks>
    /// Cette méthode est utile pour récupérer un seul enregistrement.
    /// </remarks>
    public static T? QuerySingle<T>(this IDbConnection connection, string sql, params IDataParameter[] parameters)
        where T : new()
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;

        if (parameters != null)
            foreach (var p in parameters)
                cmd.Parameters.Add(p);

        using var reader = cmd.ExecuteReader();

        if (!reader.Read())
            return default;

        return reader.MapTo<T>();
    }

    /// <summary>
    /// Exécute une commande SQL ne retournant pas de résultat
    /// (INSERT, UPDATE, DELETE).
    /// </summary>
    /// <param name="connection">La connexion à la base de données.</param>
    /// <param name="sql">La commande SQL à exécuter.</param>
    /// <param name="parameters">Les paramètres optionnels de la commande.</param>
    /// <returns>
    /// Le nombre de lignes affectées par l'exécution de la commande.
    /// </returns>
    /// <remarks>
    /// Cette méthode est généralement utilisée pour les opérations
    /// de modification de données.
    /// </remarks>
    public static int Execute(this IDbConnection connection, string sql, params IDataParameter[] parameters)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;

        if (parameters != null)
            foreach (var p in parameters)
                cmd.Parameters.Add(p);

        return cmd.ExecuteNonQuery();
    }

    #endregion

}

    
