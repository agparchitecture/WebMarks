using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using WebMarks.Core.SQLite;
using WebMarks.Models;

using Col = WebMarks.Services.Check.CheckQuery.Columns;


namespace WebMarks.Services.Check;

internal static class QueryResultConverters //TODO : remove static and set to instance 
{
    public static List<int> ToIntList(SqliteDataReader dataReader)
    {
        List<int> lst = [];
        if (dataReader is null || dataReader.HasRows == false)
            return lst;

        while (dataReader.Read())
            lst.Add(dataReader.GetIntSafe(0, -1));

        return lst;
    }

    /// <summary>
    /// Transform query result to a check value
    /// </summary>
    /// <param name="data"></param>
    /// <returns>Check with result -  default check if no result in Database</returns>
    public static UrlCheck? ToCheck(SqliteDataReader data)
    {
        if (data is null || data.HasRows == false)
            return new UrlCheck();

        UrlCheck? check = null;
        int bIdId = data.GetOrdinal("Id");

        while (data.Read())
        {
            int idChcek = data.IsDBNull(bIdId) ? -1 : data.GetInt32(bIdId);
            DateTime.TryParse(data.GetStringSafe(3), out DateTime dt); //FIXME : vérifier resultat de tryparse

            check = new UrlCheck(dt)
            {
                //FIXME : id bookmark => pas sur id bookmark car si autre source de bookmark autre valeur => sur haset de l'url?
                //FIXME : HostValid = data.GetIntSafe(4) != 0,
                //FIXME : ReturnCode = data.GetIntSafe(5),
                UrlRedirection = data.GetStringSafe(6),
                //FIXME : Error = data.GetStringSafe(7)
            };
        }

        return check;
    }

    /// <summary>
    /// Transform query result in a dictionnary of url -> check
    /// </summary>
    /// <param name="reader"></param>
    /// <returns>emty directory if no value in database or error</returns>
    public static Dictionary<string, UrlCheck?> ToDictionnary(SqliteDataReader reader)// FIXME : revoir l'ordre de génération....
    {
        if (reader == null)
            return [];

        Dictionary<string, UrlCheck?> temp = [];
        string url;
        UrlCheck check;

        int idIndex = reader.GetOrdinal(Col.ColIdMark);
        int idurl = reader.GetOrdinal(Col.ColUrl);
        int idDate = reader.GetOrdinal(Col.ColDate);
        int idHostValid = reader.GetOrdinal(Col.ColHostExist);
        int idCode = reader.GetOrdinal(Col.ColCode);
        int idRedirection = reader.GetOrdinal(Col.ColRedir);
        int idInfo = reader.GetOrdinal(Col.ColInfo);

        while (reader.Read())
        {
            url = reader.IsDBNull(idurl) ? "" : reader.GetString(idurl);
            DateTime.TryParse(reader.GetStringSafe(idDate), out DateTime dt); //FIXME : vérifier resultat de tryparse

            check = new UrlCheck(dt)
            {
                HostState = (HostExist)(reader.IsDBNull(idHostValid) ? 0 : reader.GetIntSafe(idHostValid)),
                //id bookmark
                ReturnCode = reader.GetIntSafe(idCode),
                UrlRedirection = reader.IsDBNull(idHostValid) ? "" : reader.GetString(idRedirection),
                ErrorMessage = reader.GetStringSafe(idInfo)
            };

            temp.TryAdd(url, check); //FIXME : a voir su doublons pour faire autrement
        }

        return temp;
    }

}
