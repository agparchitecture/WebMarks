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

public class LinkShowViewModel : DatasViewModelBase
{
    //TODO : EVO
    // Prévoir system d'ordre en click sur entete et menu contextuel
    // System de double filtre pour domaine et recherche
    // prévoir déselection visuelle du datagrid
    // Terminer les commands

    public ICommand Unselect { get; private set; }
    public ICommand OpenCommand { get; private set; }
    public ICommand CheckMarks { get; private set; }
    public ICommand DeleteMarks { get; private set; }
    public ICommand EditMark { get; private set; }
    public ICommand MarkInfo { get; private set; }



    private ReadOnlyObservableCollection<Mark> _showedMarks = new([]);
    private MarksFilterService _filter = new();
    private string? _filterBy;



    public ReadOnlyObservableCollection<Mark> ShowedMarks => _showedMarks;
    public ObservableCollection<Mark> Selection => Store.Selections.SelectedMarks;
    public string? FilterBy
    {
        get => _filterBy;
        set => this.RaiseAndSetIfChanged(ref _filterBy, value);
    }



    public LinkShowViewModel()
    {
        InitCommands();
        InitiObserver();
    }

    [MemberNotNull(nameof(Unselect), nameof(OpenCommand), nameof(CheckMarks), nameof(DeleteMarks), nameof(EditMark), nameof(MarkInfo))]
    public void InitCommands()
    {
        Unselect = ReactiveCommand.Create(Store.Selections.SelectedMarks.Clear).DisposeWith(Disposables);
        OpenCommand = ReactiveCommand.Create(() => { 
            
            //FIXME : if(Store.Selections.SelectedMarks.Count > 10)
            
                

            Core.UrlHelpers.UrlOpener.Open(Store.Selections.SelectedMarks); 
            }).DisposeWith(Disposables);
        DeleteMarks = ReactiveCommand.Create(() => { } /*TODO : A faire => DeleteMark*/).DisposeWith(Disposables);
        CheckMarks = ReactiveCommand
                     .Create(() =>
                        {
                            LinkValidator.CheckUrls(Store.Selections.SelectedMarks);
                            Store.Selections.SelectedMarks.Clear(); //FIXME : ne marche pas vers le datagridview
                        })
                     .DisposeWith(Disposables);
        DeleteMarks = ReactiveCommand.Create(() => { }).DisposeWith(Disposables);
        EditMark = ReactiveCommand.Create(() => { }).DisposeWith(Disposables);
        MarkInfo = ReactiveCommand.Create(() => { }).DisposeWith(Disposables);
    }


    private void InitiObserver()
    {
        Store.Selections.SelectedFolders.ToObservableChangeSet()
            .Subscribe(_ => { FilterBy = string.Empty; })
            .DisposeWith(Disposables);

        // On observe à la fois le texte de recherche et les domaines sélectionnés
        var filterPredicate = this.WhenAnyValue(
                x => x.FilterBy,
                x => x.Store.Selections.SelectedDomains.Count, // On observe le Count pour réagir aux ajouts/suppressions
                (text, _) => BuildCombinedPredicate(text)
            );

        // Pipeline DynamicData : Source -> Filtre -> Tri -> UI
        // Note: Utilisation de _filter.GetPredicate via FilterBy
        Store.Datas.Marks.ToObservableChangeSet()
            .Filter(filterPredicate)
            //     .Sort(comparer)
            .ObserveOn(AvaloniaScheduler.Instance)
            .Bind(out _showedMarks)
            .DisposeMany()
            .Subscribe()
            .DisposeWith(Disposables);
    }

    // Helper pour créer la logique de filtrage combinée
    private Func<Mark, bool> BuildCombinedPredicate(string? searchText)
    {
        var selectedHosts = Store.Selections.SelectedDomains.Select(d => UrlMetadata.FromUrl(d.Url)?.HostInfo.Host ?? "").ToList();
        //FIXME : A voir si host est à nul car spécifique ou autre

        return mark =>
        {
            // 1. Filtre par texte (votre logique existante dans _filter)
            bool matchesText = _filter.GetPredicate(searchText)(mark);

            string host;
            if (Uri.TryCreate(mark.Url, UriKind.Absolute, out Uri? uri))
            {
                host = uri.Host;
            }
            else
            {
                //FIXME : spécifique à gérer
                host = "Specific à faire";
            }


            // 2. Filtre par Host (si des domaines sont sélectionnés)
            bool matchesDomain = selectedHosts.Count == 0 ||
                                 (mark.Url != null && selectedHosts.Contains(host));



            return matchesText && matchesDomain;
        };
    }


    //TODO : à controler
    /*private IComparer<Domain> BuildComparer(string orderKey, bool isAscending)
    {
        return Comparer<Domain>.Create((x, y) =>
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x == null) return 1;
            if (y == null) return -1;

            var sorted = _order.Sort([x, y], orderKey, isAscending).ToList();
            return sorted[0] == x ? -1 : 1;
        });
    }*/

}
