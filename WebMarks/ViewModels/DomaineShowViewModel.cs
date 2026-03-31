using System;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Windows.Input;

using DynamicData;
using DynamicData.Binding;

using ReactiveUI;
using ReactiveUI.Avalonia;
using WebMarks.Models;
using WebMarks.Services.Datas;


namespace WebMarks.ViewModels;


/// <summary>
/// ViewModel gérant l'affichage, le filtrage et le tri des domaines.
/// Utilise DynamicData pour maintenir une collection réactive performante.
/// </summary>
public class DomaineShowViewModel : DatasViewModelBase
{
    // EVO :
    //  Garder la selection après filtre et ordonancement
    //  Drag
    //  Possibilité de mise en couleur plutot que filtrer les données ou mise en évidence au début et plac"ment d'un séparateur
    // --- API
    // DeleteDomaines

    /// <summary>Commande pour désélectionner tous les domaines.</summary>
    public ICommand Unselect { get; private set; }

    /// <summary>Commande pour basculer entre tri croissant et décroissant.</summary>
    public ICommand ChangeIsAscending { get; private set; }

    /// <summary>Commande pour lancer la vérification de validité des URLs sélectionnées.</summary>
    public ICommand CheckDomains { get; private set; }

    /// <summary>Commande pour supprimer les domaines sélectionnés.</summary>
    public ICommand DeleteDomains { get; private set; }



    private DomainLabel _labelType = DomainLabel.Host;
    private ReadOnlyObservableCollection<Domain> _showedDomains = new([]);
    private readonly DomainsOrderService _order = new();
    private string _orderKey = "Aucun";
    private DomainsFilterService _filter = new();
    private string? _filterBy;



    /// <summary>Définit le type de label à afficher pour les domaines.</summary>
    public DomainLabel DomaineLabel
    {
        get => _labelType;
        set => this.RaiseAndSetIfChanged(ref _labelType, value);
    }

    /// <summary>Collection filtrée et triée exposée à la Vue (Lecture seule).</summary>
    public ReadOnlyObservableCollection<Domain> ShowedDomains => _showedDomains;

    /// <summary>Récupère la liste des domaines sélectionnés depuis le Store.</summary>
    public ObservableCollection<Domain> SelectedDomains => Store.Selections.SelectedDomains;

    /// <summary>Service gérant la logique de tri des domaines.</summary>
    public DomainsOrderService OrderService => _order;

    /// <summary>Clé de tri actuelle (ex: Host, Date, etc.).</summary>
    public string OrderKey
    {
        get => _orderKey;
        set => this.RaiseAndSetIfChanged(ref _orderKey, value);
    }

    /// <summary>Pattern ou texte utilisé pour filtrer la liste des domaines.</summary>
    public string? FilterBy
    {
        get => _filterBy;
        set => this.RaiseAndSetIfChanged(ref _filterBy, value);
    }

    /// <summary>Initialise une nouvelle instance de <see cref="DomaineShowViewModel"/>.</summary>
    public DomaineShowViewModel()
    {
        InitCommands();
        InitiObserver();
    }

    /// <summary>
    /// Configure les pipelines réactifs pour le filtrage, le tri et la synchronisation avec le Store.
    /// </summary>
    private void InitiObserver()
    {
        Store.Selections.SelectedFolders.ToObservableChangeSet()
            .Subscribe(_ => { FilterBy = string.Empty; }) //FIXME : ne supprime pas le text de la textbox
            .DisposeWith(Disposables); //EVO : permettre un verrouillage avec control click par exemple qui ne remettrait pas à zéro.

        // Réinitialise le filtre lors d'un changement de catégorie (Marks)
        this.WhenAnyValue(x => x.Store.Datas.Marks)
            .Subscribe(_ => { FilterBy = string.Empty; })
            .DisposeWith(Disposables);
        //TODO : Attention double tri => à voir avec skip ou dans Domains.ToObservableChangeSet()


        // Génère le prédicat de filtrage basé sur le service dédié
        var filterPredicate = this.WhenAnyValue(x => x.FilterBy)
                            .Select(_filter.GetPredicate);

        // Génère le comparateur basé sur la clé et le sens de tri
        var comparer = this.WhenAnyValue(x => x.OrderKey, x => x.OrderService.IsAscending)
                        .Select(t => OrderService.GetComparer(t.Item1, t.Item2));

        // Pipeline DynamicData : Source -> Filtre -> Tri -> UI
        Store.Datas.Domains.ToObservableChangeSet()
            .Filter(filterPredicate)
            .Sort(comparer) // DynamicData utilisera le comparateur de façon stable
            .ObserveOn(AvaloniaScheduler.Instance)
            .Bind(out _showedDomains)
            .Subscribe()
            .DisposeWith(Disposables);
    }

    /// <summary>
    /// Initialise les commandes réactives et leurs actions associées.
    /// </summary>
    [MemberNotNull(nameof(Unselect), nameof(ChangeIsAscending), nameof(DeleteDomains), nameof(CheckDomains))]
    public void InitCommands()
    {
        ChangeIsAscending = ReactiveCommand
                            .Create(() => _order.IsAscending = !_order.IsAscending)
                            .DisposeWith(Disposables);

        Unselect = ReactiveCommand
                            .Create(Store.Selections.ClearSelectedDomains)
                            .DisposeWith(Disposables);

        DeleteDomains = ReactiveCommand
                        .Create(() => { /* TODO : Implémenter la suppression */ })
                        .DisposeWith(Disposables);

        CheckDomains = ReactiveCommand
                        .Create(() =>
                        {
                            LinkValidator.CheckUrls(Store.Selections.SelectedDomains);
                            Store.Selections.ClearSelectedDomains();
                        })
                        .DisposeWith(Disposables);
    }
}
