using System;
using System.Collections.ObjectModel;
using ReactiveUI;
using WebMarks.Models;

namespace WebMarks.ViewModels.Componments;

/// <summary>
/// Représente un élément de dossier structuré pour un affichage en arborescence (TreeView).
/// </summary>
public class FolderTreenodeItem : ReactiveObject
{
    private string _name = "";
    private bool _isSelected = false;
    private ObservableCollection<FolderTreenodeItem> _children = [];
    private bool _hasDomain;

    /// <summary>
    /// Obtient ou définit le nom de l'élément affiché dans l'arborescence.
    /// </summary>
    public string Name
    {
        get => _name;
        set => this.RaiseAndSetIfChanged(ref _name, value);
    }

    /// <summary>
    /// Obtient ou définit une valeur indiquant si cet élément est actuellement sélectionné dans l'interface.
    /// </summary>
    public bool IsSelected
    {
        get => _isSelected;
        set => this.RaiseAndSetIfChanged(ref _isSelected, value);
    }

    public bool IsEmpty => Folder.IsEmpty;

    public bool HasDomain
    {
        get => _hasDomain;
        set => this.RaiseAndSetIfChanged(ref _hasDomain, value);
    }

    /// <summary>
    /// Obtient les données du dossier source associé à cet élément d'arborescence.
    /// </summary>
    public Folder Folder { get; init; }

    /// <summary>
    /// Obtient ou définit la collection des éléments enfants (sous-dossiers) dans l'arborescence.
    /// </summary>
    public ObservableCollection<FolderTreenodeItem> Children
    {
        get => _children;
        set => this.RaiseAndSetIfChanged(ref _children, value);
    }

    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="FolderTreenodeItem"/> à partir d'un objet <see cref="Folder"/>.
    /// </summary>
    /// <param name="folder">Le dossier source à encapsuler dans l'arborescence.</param>
    public FolderTreenodeItem(Folder folder)
    {
        Name = folder.Title;
        Children = [];
        Folder = folder;

        // On observe les changements sur NbMarks ou NbDirectory du modèle
        // Dès que l'un change, on notifie que EmptyBorderColor doit être réévalué
        this.WhenAnyValue(
                x => x.Folder.NbMarks,
                x => x.Folder.NbDirectory,
                (marks, dirs) => true // On se moque de la valeur de retour
            ) 
            .Subscribe(_ =>
            {
                this.RaisePropertyChanged(nameof(IsEmpty));
            });
    }
}


/*
Pour utiliser une classe CSS-like (les "Classes" d'Avalonia), on sépare la logique en deux temps : le ViewModel expose un état (booléen), et le XAML définit une classe de style qui réagit à cet état via un Binding.
Voici la marche à suivre :
1. Le ViewModel (L'état logique)
On garde une propriété booléenne simple. Pas de couleur, pas de pinceau.

public bool IsEmpty => Folder.IsEmpty;

2. Le XAML : Définir la classe de style
Dans vos <Styles>, vous créez une classe (préfixée par un point, ex: .empty) qui définit l'apparence.

<Style Selector="TreeViewItem.empty">
    <Setter Property="BorderBrush" Value="Green"/>
    <Setter Property="BorderThickness" Value="1"/>
</Style>

3. Le XAML : Appliquer la classe dynamiquement
C'est ici que la magie opère. Avalonia permet d'ajouter ou retirer une classe selon une condition avec la syntaxe Classes.nom_de_la_classe="{Binding Propriete}".

<TreeView.ItemTemplate>
    <TreeDataTemplate ItemsSource="{Binding Children}">
        <!-- On ajoute la classe 'empty' si IsEmpty est vrai -->
        <Border Classes.empty="{Binding IsEmpty}">
            <TextBlock Text="{Binding Name}" />
        </Border>
    </TreeDataTemplate>
</TreeView.ItemTemplate>

Pourquoi utiliser cette méthode ?

* Lisibilité : C'est très proche du développement Web (HTML/CSS).
* Cumul : Vous pouvez cumuler plusieurs classes (ex: Classes.empty="{Binding IsEmpty}" Classes.selected="{Binding IsSelected}").
* Design : Votre code C# reste 100% "propre" (sans aucune dépendance graphique), ce qui est l'essence même du pattern MVVM.

Note : N'oubliez pas de bien appeler RaisePropertyChanged(nameof(IsEmpty)) dans votre constructeur (via le WhenAnyValue) pour que l'UI sache quand ajouter/retirer la classe.

*/