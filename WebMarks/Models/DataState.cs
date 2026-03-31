using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using ReactiveUI;
using WebMarks.Core;
using WebMarks.ViewModels.Componments;

namespace WebMarks.Models;

/// <summary>
/// Définit l'état des données de l'application en lecture seule pour la vue.
/// </summary>
public interface IReadonlyState
{
    /// <summary> Obtient la structure arborescente des dossiers. </summary>
    ReadOnlyObservableCollection<Folder> Structure { get; }

    /// <summary> Obtient la collection des marque-pages chargés. </summary>
    ReadOnlyObservableCollection<Mark> Marks { get; }

    /// <summary> Obtient la liste des domaines extraits des marque-pages. </summary>
    ReadOnlyObservableCollection<Domain> Domains { get; }
}

/// <summary>
/// Définit l'état des sélections utilisateur actuelles.
/// </summary>
public interface ISelectionState
{
    /// <summary> Obtient la liste des dossiers actuellement sélectionnés dans l'interface. </summary>
    ObservableCollection<FolderTreenodeItem> SelectedFolders { get; set; }

    /// <summary> Obtient la liste des domaines sélectionnés pour le filtrage. </summary>
    ObservableCollection<Domain> SelectedDomains { get; set; }

    /// <summary> Obtient la liste des marque-pages sélectionnés par l'utilisateur. </summary>
    ObservableCollection<Mark> SelectedMarks { get; set; }


    void ClearSelectedFolders();
    void ClearSelectedDomains();
    void ClearSelectedMarks();
    void ClearSelection();

}
/// <summary>
/// Conteneur d'état centralisé gérant les données chargées et les sélections de l'utilisateur.
/// Implémente <see cref="ReactiveObject"/> pour supporter la réactivité ReactiveUI.
/// </summary>
public class DatasState : ReactiveObject, IReadonlyState, ISelectionState
{
    // --- Sources de données privées ---
    private readonly ObservableCollection<Folder> _structureFolders = [];
    private readonly SilentBulkObservableCollection<Mark> _loadedMarks = [];
    private readonly SilentBulkObservableCollection<Domain> _loadedDomains = [];

    // --- Sources de sélection privées ---
    private ObservableCollection<FolderTreenodeItem> _selectedFolder = [];
    private ObservableCollection<Domain> _selectedDomain = [];
    private ObservableCollection<Mark> _selectedMarks = [];

    /// <inheritdoc/>
    public ReadOnlyObservableCollection<Folder> Structure { get; }

    /// <inheritdoc/>
    public ReadOnlyObservableCollection<Mark> Marks { get; }

    /// <inheritdoc/>
    public ReadOnlyObservableCollection<Domain> Domains { get; }

    /// <inheritdoc/>
    public ObservableCollection<FolderTreenodeItem> SelectedFolders
    {
        get => _selectedFolder;
        set => this.RaiseAndSetIfChanged(ref _selectedFolder, value);
    }

    /// <inheritdoc/>
    public ObservableCollection<Domain> SelectedDomains
    {
        get => _selectedDomain;
        set => this.RaiseAndSetIfChanged(ref _selectedDomain, value);
    }

    /// <inheritdoc/>
    public ObservableCollection<Mark> SelectedMarks
    {
        get => _selectedMarks;
        set => this.RaiseAndSetIfChanged(ref _selectedMarks, value);
    }

    /// <summary>
    /// Initialise une nouvelle instance de <see cref="DatasState"/> et lie les collections de lecture seule.
    /// </summary>
    public DatasState()
    {
        Structure = new ReadOnlyObservableCollection<Folder>(_structureFolders);
        Marks = new ReadOnlyObservableCollection<Mark>(_loadedMarks);
        Domains = new ReadOnlyObservableCollection<Domain>(_loadedDomains);
    }

    // --- LOGIQUE DES MARQUES-PAGES ---

    /// <summary>
    /// Met à jour la collection des marque-pages de manière atomique.
    /// </summary>
    internal void UpdateMarks(IEnumerable<Mark> newMarks, bool clear = true)
        => _loadedMarks.AddRange(newMarks, clear);

    /// <summary>
    /// Supprime les marque-pages spécifiés de la collection de manière groupée.
    /// </summary>
    internal void RemoveMarks(IEnumerable<Mark> marksToRemove)
        => _loadedMarks.RemoveRange(marksToRemove);

    /// <summary>
    /// Met à jour un marque-page spécifique (ex: après un check de validité) sans rafraîchir toute la liste.
    /// </summary>
    internal void ReplaceMark(Mark oldMark, Mark newMark)
        => _loadedMarks.Replace(oldMark, newMark);

    /// <summary>
    /// Trie les marque-pages en place selon une clé définie.
    /// </summary>
    internal void SortMarks<TKey>(Func<Mark, TKey> keySelector, bool ascending = true)
        => _loadedMarks.Sort(keySelector, ascending);

    // --- LOGIQUE DES DOMAINES ---

    /// <summary>
    /// Met à jour la collection des domaines avec une notification globale.
    /// </summary>
    internal void UpdateDomains(IEnumerable<Domain> newDomains, bool clear = true)
        => _loadedDomains.SetContents(newDomains);

    /// <summary>
    /// Trie les domaines chargés (ex: par nombre de marque-pages).
    /// </summary>
    internal void SortDomains<TKey>(Func<Domain, TKey> keySelector, bool ascending = true)
        => _loadedDomains.Sort(keySelector, ascending);

    // --- OPÉRATIONS GLOBALES ---

    /// <summary>
    /// Effectue une mise à jour groupée des marque-pages et des domaines associés.
    /// </summary>
    internal void Update(IEnumerable<Mark> newMarks, IEnumerable<Domain> newDomains)
    {
        using (_loadedMarks.SuppressNotifications())
        {
            UpdateMarks(newMarks);
            UpdateDomains(newDomains);
        }
    }

    /// <summary>
    /// Réinitialise l'ensemble des données (structure, marks, domaines) et vide les sélections.
    /// </summary>
    public void Clear()
    {
        _structureFolders.Clear();
        _loadedMarks.Clear();
        _loadedDomains.Clear();
        ClearSelection();
    }

    public void ClearMarks() => _loadedMarks.Clear();
    public void ClearDomains() => _loadedDomains.Clear();

    // --- SELECTION ---
    public void ClearSelectedFolders() => SelectedFolders.Clear();
    public void ClearSelectedDomains() => SelectedDomains.Clear();
    public void ClearSelectedMarks() => SelectedMarks.Clear();
    public void ClearSelection()
    {
        SelectedFolders.Clear();
        SelectedDomains.Clear();
        SelectedMarks.Clear();
    }
}
