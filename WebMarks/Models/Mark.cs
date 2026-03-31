using System.Diagnostics;
using ReactiveUI;


namespace WebMarks.Models;

/// <summary>
/// Représente un marque-page (bookmark) avec des métadonnées enrichies et une gestion de hiérarchie.
/// </summary>
[DebuggerDisplay("{Title} (Id: {Id} - parent : {Parent})")]
public class Mark : UrlBase
{
    private string _title = string.Empty;
    private int _idBookmark = -1;
    private int _idParent = -1;
    private int _orderPlace = -1;


    /// <summary>
    /// Obtient ou définit le titre du marque-page. Retourne l'URL si le titre est vide.
    /// </summary>
    public string Title
    {
        get => string.IsNullOrWhiteSpace(_title) ? Url : _title;
        set => this.RaiseAndSetIfChanged(ref _title, value);
    }

    /// <summary>
    /// Obtient ou définit l'identifiant unique du marque-page.
    /// </summary>
    public int IdBookmark
    {
        get => _idBookmark;
        set => this.RaiseAndSetIfChanged(ref _idBookmark, value);
    }

    /// <summary>
    /// Obtient ou définit l'identifiant du dossier parent.
    /// </summary>
    public int IdParent
    {
        get => _idParent;
        set => this.RaiseAndSetIfChanged(ref _idParent, value);
    }

    /// <summary>
    /// Obtient ou définit l'ordre de positionnement au sein du dossier parent.
    /// </summary>
    public int OrderPlace
    {
        get => _orderPlace;
        set => this.RaiseAndSetIfChanged(ref _orderPlace, value);
    }


    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="Mark"/> avec les paramètres spécifiés.
    /// </summary>
    /// <param name="url">L'URL du marque-page.</param>
    /// <param name="title">Le titre personnalisé du marque-page.</param>
    /// <param name="id">L'identifiant du marque-page.</param>
    /// <param name="parentId">L'identifiant du parent.</param>
    /// <param name="orderPlace">La position dans l'arborescence.</param>
    /// <param name="chk">L'état de vérification optionnel.</param>
    public Mark(string url, string title = "", int id = -1, int parentId = -1, int orderPlace = -1, UrlCheck? chk = null) : base(url, chk)
    {
        Title = title;
        IdBookmark = id;
        IdParent = parentId;
        OrderPlace = orderPlace;
    }

    /// <summary>
    /// Valide et applique la redirection suggérée par l'objet de vérification, tout en réinitialisant le titre.
    /// </summary>
    public void ConfirmRedirection()
    {
        if (string.IsNullOrEmpty(Check?.UrlRedirection))
            return;

        Title = "";
        Check = null; //FIXME : conserver le check mais le mettre à jour.
    }

}
