using System.Collections.Generic;

namespace WebMarks.Core;

public class Config
{
    //TODO : EVO
    // Add user option
    // user agent for url verification


    //Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:97.0) Gecko/20100101 Firefox/97.0

    //HttpWebRequest request = (HttpWebRequest)WebRequest.Create("http://www.example.com");
    //request.UserAgent = "Mozilla/5.0 (Windows NT 10.0; WOW64; rv:56.0) Gecko/20100101 Firefox/56.0";
    //HttpWebResponse response = (HttpWebResponse)request.GetResponse();



    //--- GENERAL
    public const string FORMATDATE = "d/M/yyyy HH:mm:ss";
    public static readonly string DOWNLOADDIRECTORY = "";

    public static string PathToSave { get; set; } = "";
    public static bool Confirm { get; set; } = true;
    public static bool ConfirmDelete { get; set; } = true;


    //Faire une bdd pour les supprimé?


    public static int TimeOut { get => 15000; }





    //---EXCEPTION TO CHECK

    public static string[] CheckException =>
        [
            "google",
            "facebook",
            "youtube"
        ];

    public static string UserAgent { get => "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:111.0) Gecko/20100101 Firefox/111.0"; }
    //Mozilla/5.0 (Windows NT x.y; Win64; x64; rv:10.0) Gecko/20100101 Firefox/107.0.1"; }


    public static int checkProcessor = 10;



    //--- FILE EXTENSIONS
    public static string[] ImagesExtension => ["jpg", "jpeg", "bmp", "tif", "gif", "png", "ico", "webp"];
    public static string[] VideoExtension => ["avi", "mov", "mpg", "mpa", "asf", "wma", "mp2", "m2p", "mp3", "dif", "vob"];
    public static string[] ArchivesExtension => ["zip", "tar", "rar", "7z", "cbz", "cbr", "cb7"];
    public static string[] DocumentExtension => ["doc", "docx", "xls", "xlsx", "pdf", "txt"];
    public static string ExeExtension => "exe";

    public static string[] FilesExtension
    => [
            .. ImagesExtension,
            .. VideoExtension,
            .. ArchivesExtension,
            .. DocumentExtension,
            ExeExtension,
        ];








}
