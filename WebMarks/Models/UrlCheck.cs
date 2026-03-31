using System;
using ReactiveUI;


namespace WebMarks.Models;

/// <summary>
/// Représente l'état de vérification d'une URL, incluant l'historique et les éventuelles redirections.
/// </summary>
public class UrlCheck : ReactiveObject //TODO : voir comment mettre à jour from db à false si update devient true;
{
    /// <summary>Url spécific et particulière</summary>
    public const int SPECIFIC = -10;
    public const int TIMEOUT = -6;
    public const int SSL_ERROR = -5;
    /// <summary>Erreur lors de la résolution de l'hôte.</summary>
    public const int ERRORHOST = -4;
    /// <summary>Erreur générale de vérification.</summary>
    public const int ERROR = -3;
    /// <summary>Aucune donnée reçue.</summary>
    public const int NODATARECEIVED = -2;
    /// <summary>Hôte introuvable ou non configuré.</summary>
    public const int NOHOST = -1;
    /// <summary>État initial, aucune vérification effectuée.</summary>
    public const int INIT = 0;
    /// <summary>L'hôte a été validé avec succès.</summary>
    public const int HOSTVALID = 1;


    private CheckState _state = CheckState.Unknown;
    private DateTime _dateCheck = DateTime.MinValue;
    private string _redirection = "";
    private int _returnCode = 0;
    private HostExist _hostState = HostExist.Unknown;
    private bool _fromDb = false;
    private bool _updated = false; //FIXMe : mettre à jour from db;
    private string _error = "";


    /// <summary>
    /// Obtient ou définit la date et l'heure de la dernière vérification effectuée.
    /// </summary>
    public DateTime DateCheck
    {
        get => _dateCheck;
        set => this.RaiseAndSetIfChanged(ref _dateCheck, value);
    }

    /// <summary>
    /// Indique si une vérification a déjà été effectuée (basé sur le code de retour).
    /// </summary>
    public bool IsChecked => ReturnCode != 0;

    public CheckState State
    {
        get => _state;
        set
        {
            this.RaiseAndSetIfChanged(ref _state, value);
            this.RaisePropertyChanged(nameof(IsChecked));
        }
    }

    /// <summary>
    /// Indique l'état de validité de l'hôte (nom de domaine).
    /// </summary>
    public HostExist HostState
    {
        get => _hostState;
        set
        {
            this.RaiseAndSetIfChanged(ref _hostState, value);
            this.RaisePropertyChanged(nameof(IsHostValid));
        }
    }

    /// <summary>
    /// Vérifie si l'hôte est valide (HostState = Valid)
    /// </summary>
    public bool IsHostValid => HostState == HostExist.Valid;

    /// <summary>
    /// Indique si le check provient de la base de donnée.
    /// </summary>
    public bool FromDb
    {
        get => _fromDb;
        private set
        { //if value != actuell => changer le statut
            this.RaiseAndSetIfChanged(ref _fromDb, value);
        }
    }

    /// <summary>
    /// Indique si le check vient d'être mis à jour
    /// </summary>
    public bool Updated
    {
        get => _updated;
        private set
        {
            this.RaiseAndSetIfChanged(ref _updated, value);
            FromDb = false;
        }
    }

    /// <summary>
    /// Obtient le code de retour HTTP renvoyé par le serveur.
    /// 0 par défaut au moment de l'initialisation et si non vérifié
    /// </summary>
    public int ReturnCode
    {
        get => _returnCode;
        set => this.RaiseAndSetIfChanged(ref _returnCode, value);
    }

    /// <summary>
    /// Indique si la réponse HTTP est comprise dans la plage de succès (200-299).
    /// </summary>
    public bool IsValid => ReturnCode is >= 200 and < 300;

    /// <summary>
    /// Indique si une erreur a été signalée lors de la vérification.
    /// </summary>
    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    /// <summary>
    /// Indique si une URL de redirection a été détectée lors de la vérification.
    /// </summary>
    public bool IsRedirected => !string.IsNullOrEmpty(UrlRedirection);

    /// <summary>
    /// Obtient ou définit l'URL vers laquelle la ressource est redirigée.
    /// </summary>
    public string UrlRedirection
    {
        get => _redirection;
        set
        {
            this.RaiseAndSetIfChanged(ref _redirection, value);
            this.RaisePropertyChanged(nameof(IsRedirected));
        }
    }

    /// <summary>
    /// Obtient le message d'erreur si la vérification a échoué.
    /// </summary>
    public string ErrorMessage
    {
        get => _error;
        set => this.RaiseAndSetIfChanged(ref _error, value);
    }

    /// <summary>
    /// initialise une nouvelle instance de la classe <see cref="UrlCheck"/>.
    /// </summary>
    public UrlCheck() { DateCheck = DateTime.Now; }

    /// <summary>
    /// initialise une nouvelle instance de la classe <see cref="UrlCheck"/> avec une date de vérification spécifique.
    /// </summary>
    /// <param name="dt">La date de vérification initiale.</param>
    public UrlCheck(DateTime dt, CheckState state = CheckState.Unknown)
    {
        DateCheck = dt;
        State = state;
    }



    /// <summary>
    /// Réinitialise l'état de vérification en remettant la date à sa valeur par défaut.
    /// </summary>
    public void Reset()
    {
        DateCheck = DateTime.MinValue;
        HostState = HostExist.Unknown;
        ReturnCode = 0;
        UrlRedirection = "";
        ErrorMessage = "";
        State = CheckState.Unknown;
        Updated = false;
        FromDb = false;
    }


    public static UrlCheck FromError(int error = ERROR, string message = "Erreur")
    {
        return new(DateTime.Now)
        {
            DateCheck = DateTime.Now,
            State = CheckState.Error,
            ReturnCode = error,
            ErrorMessage = message
        };
    }

    public void UpdateFromCheck(UrlCheck newCheck)
    {
        DateCheck = newCheck.DateCheck;
        ErrorMessage = newCheck.ErrorMessage;
        FromDb = false;
        HostState = newCheck.HostState;
        ReturnCode = newCheck.ReturnCode;
        State = CheckState.Finish;
        UrlRedirection = newCheck.UrlRedirection;
    }




    public static UrlCheck BuildOnSpecific() => BuildError(SPECIFIC);
    public static UrlCheck BuildOnTimeOut(string? message = null) => BuildError(TIMEOUT, message);
    public static UrlCheck BuildOnSslError(string? message = null) => BuildError(SSL_ERROR, message);
    public static UrlCheck BuildOnErrorHost(string? message = null) => BuildError(ERRORHOST, message);
    public static UrlCheck BuildOnError(string? message = null) => BuildError(ERROR, message);
    public static UrlCheck BuildOnNoDataReceived(string? message = null) => BuildError(NODATARECEIVED, message);
    public static UrlCheck BuildOnNoHost(string? message = null) => BuildError(NOHOST, message);

    public static UrlCheck BuildError(int errorCode, string? message = null)
    {
        string defaultMessage = errorCode switch
        {
            SPECIFIC => "URL spécifique",
            TIMEOUT => "Timeout lors de la vérification",
            SSL_ERROR => "Erreur SSL lors de la vérification",
            ERRORHOST => "Erreur lors de la résolution de l'hôte",
            ERROR => "Erreur générale de vérification",
            NODATARECEIVED => "Aucune donnée reçue",
            NOHOST => "Hôte introuvable ou non configuré",
            _ => "Erreur inconnue"
        };

        return new(DateTime.Now)
        {
            DateCheck = DateTime.Now,
            State = CheckState.Finish,
            ReturnCode = errorCode,
            ErrorMessage = message ?? defaultMessage,
            FromDb = false
        };
    }

}
