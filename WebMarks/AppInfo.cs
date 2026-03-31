using System;
using System.Reflection;

namespace WebMarks;

internal class AppInfo
{
    public const string APP_SHORT_NAME = "WebMarks";
    public static string APP_NAME => "WebMarks";
    public static string APP_DESCRIPTION => "Logiciel de gestion des marquepages des navigateurs web";


    public const string DEVELOPPER = "Philippe Godard";
    public const string START_DATE = "Avril 2026";
    public readonly string COPYRIGTH = /*&#169;*/ "© AGP-Architecture (Philippe Godard) 2026" + (DateTime.Now.Year == 2026 ? "" : " - " + DateTime.Now.Year);
    public readonly Version Version = Assembly.GetExecutingAssembly().GetName().Version ?? new("0.1.0.0");
    public const string REPO_URI = "https://github.com/agparchitecture/WebMarks";

}