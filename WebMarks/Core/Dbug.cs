using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace WebMarks.Core;

public static class Dbug
{
    [Conditional("DEBUG")]
    public static void Exception(Exception ex, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => ToConsole(ex.Message, file, line);

    public static void ToConsole(string message, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => Debug.WriteLine($"DEBUG : File : {file} - Ligne {line}" + Environment.NewLine + message);

    [Conditional("DEBUG")]
    public static void FromException(string message, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => Debug.WriteLine("EXCEPTION : " + message);

    [Conditional("DEBUG")]
    public static void FromException(Exception ex, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        string message = $"EXCEPTION : {file} - {line}" + Environment.NewLine + ex.Message + Environment.NewLine + ex.StackTrace;
        WriteMessage(message);
    }

    [Conditional("DEBUG")]
    public static void FromException(string message, Exception ex, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => WriteMessage($"EXCEPTION : {file} - {line}" + Environment.NewLine + message + Environment.NewLine + ex.Message + Environment.NewLine + ex.StackTrace);

    [Conditional("DEBUG")]
    public static void WriteMessage(string message)
        => Debug.WriteLine(message);

    [Conditional("DEBUG")]
    public static void UserCanceled(string message = "Annulation par l'utilisateur")
        => Debug.WriteLine(message);

}
