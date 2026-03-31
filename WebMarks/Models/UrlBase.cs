using System;
using System.Diagnostics;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;

using ReactiveUI;

using WebMarks.Core.UrlHelpers;
using WebMarks.Models;

/// <summary>
/// Classe de base abstraite représentant une URL avec gestion réactive de sa validité et de son état de vérification.
/// </summary>
[DebuggerDisplay("{Url} | Specific={IsSpecific} | Checked={IsChecked}")]
public abstract class UrlBase : ReactiveObject, IDisposable
{
    public CompositeDisposable _disposable = [];
    private string _url = string.Empty;
    private UrlCheck? _check;
    private bool _isSpecific = true;
    private readonly ObservableAsPropertyHelper<bool> _isChecked;

    /// <summary>
    /// Obtient ou définit l'adresse URL.
    /// </summary>
    public string Url
    {
        get => _url;
        set => this.RaiseAndSetIfChanged(ref _url, value);
    }

    /// <summary>
    /// Obtient ou définit l'objet de vérification associé à l'URL.
    /// </summary>
    public UrlCheck? Check
    {
        get => _check;
        set => this.RaiseAndSetIfChanged(ref _check, value);
    }

    /// <summary>
    /// Indique si l'URL a été vérifiée (si l'objet <see cref="Check"/> n'est pas nul).
    /// </summary>
    public bool IsChecked => _isChecked.Value;

    /// <summary>
    /// Indique si l'URL a été vérifiée (si l'objet <see cref="Check"/> n'est pas nul).
    /// </summary>
    public bool IsSpecific => _isSpecific;

    /// <summary>
    /// Indique si l'URL a été vérifiée (si l'objet <see cref="Check"/> n'est pas nul).
    /// </summary>
    public bool IsHttps => _url.StartsWith("https://");

    /// <summary>
    /// Gère la désinscription automatique des flux réactifs.
    /// </summary>
    protected readonly CompositeDisposable _cleanUp = [];


    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="UrlBase"/> en configurant les flux réactifs.
    /// </summary>
    protected UrlBase()
    {
        _isChecked = this.WhenAnyValue(x => x.Check) //TODO : à vérifier
            .Select(c => c != null)
            .ToProperty(this, x => x.IsChecked)
            .DisposeWith(_disposable);
    }

    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="UrlBase"/> avec une URL et un état de vérification optionnel.
    /// </summary>
    /// <param name="url">L'URL initiale.</param>
    /// <param name="check">L'état de vérification initial.</param>
    protected UrlBase(string url, UrlCheck? check = null) : this()
    {
        ComputeUrl(url);
        if (check is not null)
            Check = check;
    }



    /// <summary>
    /// Définit la logique spécifique de validation de l'URL dans les classes dérivées.
    /// </summary>
    /// <param name="url">L'URL à évaluer.</param>
    /// <returns><c>true</c> si l'URL est valide ; sinon, <c>false</c>.</returns>
    private void ComputeUrl(string url)
    {
        if (UrlInfoHelper.IsSpecificUrl(url, out string content))
        {
            _isSpecific = true;
            Url = content;
        }
        else
        {
            _isSpecific = false;
            //Pour les domains ou les url sans http ou https transmis.
            if (!url.StartsWith("https://") && !url.StartsWith("http://"))
                Url = "https://" + url;
            else
                Url = url;
        }

        this.RaisePropertyChanged(nameof(IsSpecific));
    }

    /// <summary>
    /// Met à jour simultanément l'URL et l'état de vérification, déclenchant les recalculs réactifs.
    /// </summary>
    /// <param name="url">La nouvelle URL.</param>
    /// <param name="check">Le nouvel état de vérification.</param>
    public void ExecuteUpdate(string url, UrlCheck? check = null)
    {
        ComputeUrl(url);
        Check = check;
    }

    /// <summary>
    /// Tente de convertir la chaîne URL en un objet <see cref="Uri"/> valide.
    /// </summary>
    /// <param name="uri">L'objet Uri résultant en cas de succès.</param>
    /// <returns><c>true</c> si la création de l'Uri a réussi ; sinon, <c>false</c>.</returns>
    public virtual bool TryToUri(out Uri? uri)
    {
        uri = null;
        if (IsSpecific) return false;
        return Uri.TryCreate(_url, UriKind.Absolute, out uri);
    }

    /// <summary>
    /// Applique une redirection vers une nouvelle URL si une redirection valide est disponible dans l'objet de vérification.
    /// </summary>
    /// <returns><c>true</c> si la redirection a été appliquée ; sinon, <c>false</c>.</returns>
    public bool ValidRedirection()
    {
        if (Check == null || string.IsNullOrWhiteSpace(Check.UrlRedirection))
            return false;

        Url = Check.UrlRedirection;
        return true;
    }

    /// <summary>
    /// Réinitialise l'état de vérification en le définissant à <c>null</c>.
    /// </summary>
    protected void ResetCheck() => Check = null;

    /// <summary>
    /// Libère les abonnements réactifs pour éviter les fuites de mémoire.
    /// </summary>
    public void Dispose()
    {
        _cleanUp.Dispose();
        GC.SuppressFinalize(this);
    }
}