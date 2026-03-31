using System.Diagnostics;
using ReactiveUI;

namespace WebMarks.Models;

/// <summary>
/// Représente un dossier de marque-pages au sein de la hiérarchie.
/// </summary>
[DebuggerDisplay("{Title}(m:{NbMarks}-d:{NbDirectory})")]
public class Folder : ReactiveObject
{
    private string _name = "???";
    private int _id = -1;
    private int _parentId = -1;
    private int _position = -1;
    private int _nbMarks = 0;
    private int _nbDirectory = 0;

    /// <summary>
    /// Obtient ou définit le nom affiché du dossier.
    /// </summary>
    public string Title
    {
        get => _name;
        set { this.RaiseAndSetIfChanged(ref _name, value); }
    }

    /// <summary>
    /// Obtient ou définit l'identifiant unique du dossier.
    /// </summary>
    public int Id
    {
        get => _id;
        set { this.RaiseAndSetIfChanged(ref _id, value); }
    }

    /// <summary>
    /// Obtient ou définit l'identifiant du dossier parent.
    /// </summary>
    public int ParentId
    {
        get => _parentId;
        set { this.RaiseAndSetIfChanged(ref _parentId, value); }
    }

    /// <summary>
    /// Obtient ou définit la position d'affichage du dossier dans son répertoire parent.
    /// </summary>
    public int Position
    {
        get => _position;
        set { this.RaiseAndSetIfChanged(ref _position, value); }
    }

    /// <summary>
    /// Obtient ou définit le nombre de marque-pages contenus dans ce dossier.
    /// </summary>
    public int NbMarks
    {
        get => _nbMarks;
        set
        {
            this.RaiseAndSetIfChanged(ref _nbMarks, value);
            this.RaisePropertyChanged(nameof(IsEmpty));
        }
    }

    /// <summary>
    /// Obtient ou définit le nombre de sous-dossiers contenus dans ce dossier.
    /// </summary>
    public int NbDirectory
    {
        get => _nbDirectory;
        set
        {
            this.RaiseAndSetIfChanged(ref _nbDirectory, value);
            this.RaisePropertyChanged(nameof(IsEmpty));
        }
    }

    /// <summary>
    /// Indique si le dossier est vide (ne contient ni marque-pages, ni sous-dossiers).
    /// </summary>
    public bool IsEmpty
    {
        get => NbMarks == 0 && NbDirectory == 0;
    }

    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="Folder"/> avec un titre par défaut.
    /// </summary>
    public Folder()
    { Title = "New"; }

    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="Folder"/> avec un nom spécifique.
    /// </summary>
    /// <param name="name">Le nom du dossier.</param>
    public Folder(string name)
    {
        Title = name;
    }

    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="Folder"/> avec un identifiant et un nom.
    /// </summary>
    /// <param name="id">L'identifiant du dossier.</param>
    /// <param name="name">Le nom du dossier.</param>
    public Folder(int id, string name) : this(name)
    {
        Id = id;
    }

    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="Folder"/> avec une configuration hiérarchique complète.
    /// </summary>
    /// <param name="id">L'identifiant du dossier.</param>
    /// <param name="parent">L'identifiant du parent.</param>
    /// <param name="position">La position d'affichage.</param>
    /// <param name="name">Le nom du dossier.</param>
    public Folder(int id, int parent, int position, string name)
    {
        Id = id;
        ParentId = parent;
        Position = position;
        _name = name;
    }

    /// <summary>
    /// Retourne une représentation textuelle du dossier incluant son titre et le nombre de marque-pages.
    /// </summary>
    /// <returns>Une chaîne de caractères décrivant le dossier.</returns>
    public override string ToString()
        => Title + " (" + NbMarks + ")";
}

