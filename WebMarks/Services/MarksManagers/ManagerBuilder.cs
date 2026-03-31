using System;
using System.Diagnostics.CodeAnalysis;
using WebMarks.Core.Utils;
using WebMarks.Services.Managers.FFox;

namespace WebMarks.Services.MarksManagers;

internal class ManagerBuilder
{
    internal static MarksManager CreateEmpty()
        => new EmptyManager();

    internal static bool TryBuildManager(WebBrowserEnum browser, string fileName, [NotNullWhen(true)] out MarksManager? manager, out Exception? exception)
    {
        exception = null; manager = null;

        try
        {
            // 1. On instancie le bon manager selon le navigateur
            MarksManager factory = browser switch
            {
                WebBrowserEnum.FireFox => new FFoxManager(),
                // WebBrowserEnum.Chrome => new ChromeManager(),
                _ => throw new NotSupportedException($"Browser '{browser}' is not supported.")
            };

            // 2. On crée le fichier et on tente l'ouverture
            fileName = createFileName(browser, fileName);
            if (!factory.OpenFile(fileName))
                throw new InvalidOperationException($"{factory.GetType().Name} failed to open file: {fileName}");
            manager = factory;

            // 3. Si on arrive ici sans exception, c'est un succès
            return true;
        }
        catch (Exception ex)
        {
            exception = ex;
            manager = CreateEmpty();
            return false;
        }
    }



    internal static bool TryBuildManagerFromSqlite(string fileName, [NotNullWhen(true)] out MarksManager? manager, out Exception? exception)
    {
        exception = null; manager = null;

        try
        {
            MarksManager factory = new FFoxManager();

            if (!factory.OpenFile(fileName))
                throw new InvalidOperationException($"{factory.GetType().Name} failed to open file: {fileName}");
            
            manager = factory;
            return true;
        }
        catch (Exception ex)
        {
            exception = ex;
            manager = CreateEmpty();
            return false;
        }
    }




    private static string createFileName(WebBrowserEnum browser, string filName)
    {
        return browser switch
        {
            WebBrowserEnum.FireFox => FFoxInfo.ProfilFile(filName),
            // WebBrowserEnum.Chrome => new ChromeManager(),
            _ => throw new NotSupportedException($"Browser '{browser}' is not supported.")
        };
    }



}

