using ReactiveUI;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;


namespace WebMarks.ViewModels;

/// <summary>
/// ViewModel principal gérant la logique métier de l'interface, 
/// notamment la recherche et la synchronisation des données.
/// </summary>
public class MainViewModel : DatasViewModelBase
{

    /// <summary> Valeur actuelle saisie dans le champ de recherche. </summary>
    private string _searchValue = "";

    //ProgressValue

    /// <summary>
    /// Obtient ou définit la valeur de recherche avec notification de changement.
    /// </summary>
    public string SearchValue
    {
        get => _searchValue;
        set => this.RaiseAndSetIfChanged(ref _searchValue, value);
    }


    /// <summary>
    /// Initialise une nouvelle instance de <see cref="MainViewModel"/>.
    /// Configure l'observation réactive du champ de recherche.
    /// </summary>
    public MainViewModel()
    {
        // Observe les changements de SearchValue pour déclencher la logique de recherche
        this.WhenAnyValue(x => x.SearchValue)
            .Subscribe(Search)
            .DisposeWith(Disposables);
    }


    /// <summary>
    /// Exécute la logique de recherche basée sur <see cref="SearchValue"/>.
    /// </summary>
    private void Search(string search)
        => Store?.Search(search);

}
