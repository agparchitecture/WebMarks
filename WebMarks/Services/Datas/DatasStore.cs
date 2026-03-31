using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ReactiveUI;
using WebMarks.Models;
using WebMarks.Services.Check;
using WebMarks.Services.MarksManagers;
using WebMarks.Services.Validator;
using System.Reactive.Linq;
using System.Threading;
using System.Reactive.Disposables;
using ReactiveUI.Avalonia;
using DynamicData.Binding;
using System.Reactive.Disposables.Fluent;
using System.Collections.Specialized;
using System.Reactive;
using WebMarks.ViewModels.Componments;


namespace WebMarks.Services.Datas;

internal sealed class DatasStore : ReactiveObject
{

    #region Singelton - thread-safe whithout lock

    private static readonly Lazy<DatasStore> lazy = new(() => new());

    public static DatasStore Instance { get { return lazy.Value; } }
    private DatasStore()
    {
        _urlValidator = new(_checkManager);

        _datas.SelectedFolders.ObserveCollectionChanges()
            .Throttle(TimeSpan.FromMilliseconds(100))
            .ObserveOn(AvaloniaScheduler.Instance)
            .SelectMany(async change => { await UpdateMarks(change); return Unit.Default; })
            .Subscribe()
            .DisposeWith(_disposables);
    }

    #endregion



    //Services & task
    private readonly CompositeDisposable _disposables = [];
    private CancellationTokenSource? _loadingCts;
    private MarksManager? _marksManager;
    private readonly CheckManager _checkManager = new();
    private bool _isLoading = false;
    // Datas
    private DatasState _datas = new();



    // --- GENERAL
    public string FileName => _marksManager?.FileOpen ?? string.Empty;
    public bool CheckConnected => _checkManager.IsConnected;
    public bool IsLoading { get => _isLoading; private set => this.RaiseAndSetIfChanged(ref _isLoading, value); }
    public IReadonlyState Datas => _datas;
    public ISelectionState Selections => _datas;











    public MarksManager? MarkManager
    {
        get => _marksManager;
        set => this.RaiseAndSetIfChanged(ref _marksManager, value);
    }


    private IEnumerable<Domain>? CreateDomains(List<Mark> marks) 
    {
        var grouped = marks
            .GroupBy(x => HostInfo.DomainFromUrlm(x.Url) ?? "ERROR") //TODO : voir en fonction de la demande d'affichage
            .Select(g => new Domain(g.Key, g.Count()));

        _datas.UpdateDomains(grouped, true); //TODO : A déplacer

        return grouped;
    }

    public async Task LoadCheck(CancellationToken token)
    {
        // On travaille sur des copies locales pour éviter les erreurs de modification de collection
        IEnumerable<Mark> marksCopy = _datas.Marks.ToList();
        var domainsCopy = _datas.Domains.ToList();

        await Task.Run(() =>
        {
            // Update Marks
            var mUrls = marksCopy.Select(x => x.Url).ToArray();
            var mChecks = _checkManager.GetCheckListFromUrls(mUrls);

            foreach (var ma in marksCopy)
            {
                if (token.IsCancellationRequested) return;
                if (mChecks.TryGetValue(ma.Url, out var chk)) ma.Check = chk;
            }

            // Update Domains
            var dUrls = domainsCopy.Select(x => x.Url).ToArray();
            var dChecks = _checkManager.GetCheckListFromUrls(dUrls);

            foreach (var dom in domainsCopy)
            {
                if (token.IsCancellationRequested) return;
                if (dChecks.TryGetValue(dom.Url, out var chk)) dom.Check = chk;
            }

        }, token);
    }

    public void Close()
    {
        _loadingCts?.Cancel();
        MarkManager?.Close();
        //FIXME : MarkManager?.Dispose();
        MarkManager = new EmptyManager();
        _datas.Clear();
    }

    public void Dispose()
    {
        //MarkManager?.Dispose();
        _loadingCts?.Dispose();
        _disposables.Dispose();

        _loadingCts = null;
    }

    internal void Search(string search)
    {
        //MarksManager?.
    }


    private async Task LoadMarks()
    {
        _loadingCts?.Cancel();
        _loadingCts?.Dispose();
        _loadingCts = new();
        var token = _loadingCts.Token;

        var selectedIds = _datas.SelectedFolders.Select(x => x.Folder).ToList(); //FIXME : récupérer le dossier dernièrement selectionné

        if (selectedIds.Count == 0 || MarkManager == null || MarkManager is EmptyManager)
        {
            _datas.ClearMarks();
            _datas.ClearDomains();
            return;
        }

        try
        {
            IsLoading = true;

            var results = await Task.Run(() =>
                MarkManager.MarksConnector.FromFolders(selectedIds), token);

            if (token.IsCancellationRequested) return;

            _datas.UpdateMarks(results, clear: true);
            CreateDomains(results);

            await LoadCheck(token);
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (!token.IsCancellationRequested) IsLoading = false;
        }
    }

    private async Task UpdateMarks(EventPattern<NotifyCollectionChangedEventArgs> change)
    {
        var args = change.EventArgs;

        switch (args.Action)
        {
            case NotifyCollectionChangedAction.Reset:
                _datas.ClearMarks();
                _datas.ClearDomains();
                return;

            case NotifyCollectionChangedAction.Remove:
                if (args.OldItems != null)
                {
                    var folderIdsToRemove = args.OldItems
                        .Cast<FolderTreenodeItem>()
                        .Select(x => x.Folder.Id)
                        .ToList();

                    var marksToRemove = _datas.Marks
                        .Where(m => folderIdsToRemove.Contains(m.IdParent))
                        .ToList();

                    _datas.RemoveMarks(marksToRemove);
                    CreateDomains([.. _datas.Marks]);
                }
                return;

            case NotifyCollectionChangedAction.Add:
            default:
                await LoadMarks(); //FIXME : envoyer le dossier ajouté
                return;
        }
    }


    private UrlValidator _urlValidator; internal UrlValidator Validator => _urlValidator;

}
























/*private async Task AddMarksFromFolders(IEnumerable<long> folderIds, CancellationToken token)
{
    if (MarkManager == null || MarkManager is EmptyManager) return;

    try
    {
        IsLoading = true;
        // On ne récupère que les marks des NOUVEAUX dossiers
        var newMarks = await Task.Run(() => MarkManager.MarksConnector.FromFolders(folderIds), token);

        if (token.IsCancellationRequested) return;

        // AddRange ajoute à la suite et notifie l'UI une seule fois (Reset)
        _datas.UpdateMarks(newMarks, clear: false);

        // On recalcule les domaines sur l'ensemble de la collection Marks
        CreateDomains(_datas.Marks.ToList());

        await LoadCheck(token);
    }
    finally
    {
        if (!token.IsCancellationRequested) IsLoading = false;
    }
}*/





/*Pour simplifier et rendre ton code plus robuste(surtout si tu passes en multi-sélection), utilise le pattern matching moderne de C#.
Voici la version la plus courte et propre :

if (change.EventArgs.OldItems?[0] is FolderTreenodeItem removedItem)
{
// Utilise 'removedItem' ici
}

Pourquoi c'est mieux ?

1. Sécurité : Le? gère le cas où OldItems est nul.
2. Précision : OldItems est une liste (IList). En prenant l'index [0], tu extrais l'élément directement.
3. Concision : Tu combines la conversion (as) et le test de nullité (is not null) en une seule ligne.

Si tu gères plusieurs éléments d'un coup (Multi-sélection) :
Si plusieurs dossiers sont retirés en même temps (ex: un "Tout déselectionner"), il vaut mieux utiliser OfType<T> :

foreach (var item in change.EventArgs.OldItems?.OfType<FolderTreenodeItem>() ?? [])
{
// Logique pour chaque dossier retiré
}

------------------------------
Souhaites - tu adapter cette logique pour :

*Mettre à jour tes Marks en supprimant uniquement ceux du dossier retiré ?
* Gérer l'annulation (Cancel) d'une tâche de fond si le dossier n'est plus sélectionné ?
* 


*/

// ==============================================================================


//[ReactiveProperty] -> Reactive.Fody
//EVO : domain à grouper par la définition du type souhaité : fill domaine, maindopmain, autorité, ...


/*private void UpdateChecks() //TODO : Lancé en arrière plan avec un canceltoken
{





    var cm = _checkManager.GetCheckListFromUrls([.. Marks.Select(x => x.Url)]);
    var dm = _checkManager.GetCheckListFromUrls([.. Domains.Select(x => x.Url)]);

    foreach (Mark ma in Marks)
    {
        if (cm.TryGetValue(ma.Url, out UrlCheck? chk) && chk is not null)
            ma.Check = chk;
    }

    if (Domains.Count != 0)
        foreach (Domain dom in Domains)
        {
            if (dm.TryGetValue(dom.Url, out UrlCheck? chk) && chk is not null)
                dom.Check = chk;
        }


    //TODO : Domaines à faire

}


/*public async Task LoadCheck()
{
    Task mc = Task.Run(LoadMarkCheck);
    Task dc = Task.Run(LoadDomainCheck);

    await Task.WhenAll(mc, dc);
}*/

/*private void LoadMarkCheck()
{
    string[] m = [.. Marks.Select(x => x.Url)];
    var cm = _checkManager.GetCheckListFromUrls(m);

    if (Marks.Count == 0)
        return;

    foreach (Mark ma in Marks)
    {
        if (cm.TryGetValue(ma.Url, out UrlCheck? chk) && chk is not null)
            ma.Check = chk;
    }
}


private void LoadDomainCheck()
{
    string[] d = [.. Domains.Select(x => x.Url)];
    var dm = _checkManager.GetCheckListFromUrls(d);

    if (Domains.Count == 0)
        return;

    foreach (Domain dom in Domains)
    {
        if (dm.TryGetValue(dom.Url, out UrlCheck? chk) && chk is not null)
            dom.Check = chk;
    }
}

/*public async Task LoadCheck()
{
var result = await Task.Run(() =>
{
    var markChecks = _checkManager.GetCheckListFromUrls([.. Marks.Select(x => x.Url)]);
    var domainChecks = _checkManager.GetCheckListFromUrls([.. Domains.Select(x => x.Url)]);
    return (markChecks, domainChecks);
});

foreach (var ma in Marks)
    if (result.markChecks.TryGetValue(ma.Url, out var chk))
        ma.Check = chk;

foreach (var dom in Domains)
    if (result.domainChecks.TryGetValue(dom.Url, out var chk))
        dom.Check = chk;
}*/






/*csharp

// La structure de données pure
public class AppDataState : ReactiveObject 
{
    public ObservableCollection<Mark> Marks { get; } = [];
    public ObservableCollection<Domain> Domains { get; } = [];
    // ... tes autres propriétés
}

// Le service qui manipule les données
public class AppDatasServices 
{
    // Composition : Le service contient l'état
    public AppDataState State { get; } = new();

    public async Task RefreshMarks() 
    {
        var data = await _connector.Fetch();
        State.Marks.Clear();
        State.Marks.AddRange(data);
    }
}

Utilisez le code avec précaution.
Mon conseil :
Appelle ta classe de données AppDataState. C'est très clair : d'un côté tu as le Service (qui fait l'action) et de l'autre le State (qui contient l'information).




Si tu déplaces les données dans
AppDataState, ta classe AppDatasServices change de nature : elle devient un gestionnaire ou un orchestrateur.
Voici les noms les plus adaptés pour ton service, selon la nuance que tu veux donner :
1. AppDataManager (Le plus courant)
C'est le nom idéal si la classe sert à manipuler les données (charger, filtrer, mettre à jour, sauvegarder).

    Pourquoi ? "Manager" indique que c'est lui qui prend les décisions (ex: lancer le UpdateMarks quand la sélection change).

2. MarkService ou BookmarkService
Si ton application tourne principalement autour des "Marks" (favoris/marques-pages), un nom plus spécifique est souvent préférable à "AppDatas" qui est un peu générique.

    Pourquoi ? C'est plus précis. On sait tout de suite que ce service gère la logique métier des marques-pages.

3. AppCoordinator
Si ce service sert surtout à faire le lien entre plusieurs parties (le MarksManager, le CheckManager, et l'UI).

    Pourquoi ? "Coordinator" indique que son rôle principal est de faire circuler l'information entre les différents composants.

À quoi ressemblerait la structure finale ?
csharp

// LE CONTENEUR DE DONNÉES (L'état)
public class AppDataState : ReactiveObject {
    public ObservableCollection<Mark> Marks { get; } = [];
    public ObservableCollection<Domain> Domains { get; } = [];
    // ... toutes les propriétés réactives
}

// LE CERVEAU (Le service)
public class AppDataManager {
    // Il possède l'état (Composition)
    public AppDataState State { get; } = new();

    private readonly MarksManager _marksManager;
    private readonly CheckManager _checkManager;

    // C'est ici qu'on trouve les méthodes UpdateMarks(), LoadCheck(), etc.
    public async Task RefreshAsync() {
        var results = await _marksManager.Fetch();
        State.Marks.AddRange(results);
    }
}

Utilisez le code avec précaution.
Mon conseil :
Utilise AppDataManager. C'est un duo très clair :

    AppDataState : "Quelles sont les données actuelles ?" (Passif/Données)
    AppDataManager : "Comment est-ce que je mets à jour ces données ?" (Actif/Logique)
    
    
    */
















/*C'est une excellente intuition. Si ton application grossit, un seul gros DatasState devient un "God Object" difficile à maintenir. Séparer les Données (ce qui vient de la source) de la Sélection (l'état de l'interface) est une stratégie très efficace.
Voici comment structurer cette séparation pour garder un Store propre et modulaire :
1. Scinder en deux sous-états
On crée deux classes distinctes, chacune avec sa propre interface de lecture seule.

* NavigationState : Gère ce que l'utilisateur fait (sélections, filtres, recherche).
* LibraryState : Gère les données brutes chargées (Marks, Domains, Structure).

// État de l'UI (Sélections)public class NavigationState : ReactiveObject, INavigationState {
public ObservableCollection<FolderTreenodeItem> SelectedFolders { get; } = [];
public ObservableCollection<Mark> SelectedMarks { get; } = [];
}
// État des Données (Contenu)public class LibraryState : ReactiveObject, ILibraryState {
private readonly SilentBulkObservableCollection<Mark> _marks = [];
public ReadOnlyObservableCollection<Mark> Marks { get; }

public LibraryState() {
    Marks = new ReadOnlyObservableCollection<Mark>(_marks);
}

// Le Store utilisera cette méthode pour injecter les données
internal void SetMarks(IEnumerable<Mark> marks) => _marks.AddRange(marks);
}

2. Le Store comme "Chef d'orchestre"
Le AppDatasServices ne contient plus les listes, il contient les deux états et la logique pour les faire interagir.

internal sealed class AppDatasServices : ReactiveObject {
// Les états complets (internes)
private readonly NavigationState _nav = new();
private readonly LibraryState _lib = new();

// Les vues sécurisées (publiques)
public INavigationState Nav => _nav;
public ILibraryState Lib => _lib;

private AppDatasServices() {
    // La logique de liaison reste ici :
    // "Quand la sélection change dans Nav, mettre à jour les données dans Lib"
    _nav.SelectedFolders.ObserveCollectionChanges()
        .Subscribe(_ => UpdateMarks());
}
}

3. Impact sur le ViewModel
Le ViewModel ne s'abonne qu'à ce dont il a besoin. C'est plus léger et plus explicite.

public class TreeDirViewModel : DatasViewModelBase {
// Accès direct aux dossiers sélectionnés pour le TreeView
public ObservableCollection<FolderTreenodeItem> Selection => Store.Nav.SelectedFolders;

// Accès aux données pour l'affichage
public ILibraryState Data => Store.Lib;
}

Les bénéfices de cette approche :

1. Responsabilité Unique : Si tu as un bug de sélection, tu sais qu'il est dans NavigationState. Si les données sont fausses, c'est dans LibraryState.
2. Évolutivité : Tu peux ajouter un SearchState ou un SettingsState plus tard sans toucher au reste.
3. Performance : Tu peux réinitialiser LibraryState (quand tu fermes un fichier) sans forcément perdre tes préférences de navigation.
4. Testabilité : Tu peux tester la logique de ton Store en simulant uniquement un changement dans NavigationState.

------------------------------
Pour que cette séparation soit parfaite, sur quel aspect souhaites-tu te concentrer ?

* La gestion du nettoyage (Clear) des deux états lors de la fermeture d'un projet ?
* La mise en place de la recherche (Filtering) (doit-elle aller dans Nav ou dans Lib) ?
* L'organisation des interfaces pour garantir que le ViewModel ne puisse pas modifier Lib ?






Tu as tout à fait raison. En centralisant la logique de synchronisation entre les différents états (Sélection → Chargement → Mise à jour des données), le AppDatasServices risque de devenir ce qu'on appelle une "God Class" : un fichier de 2000 lignes impossible à maintenir.
Pour éviter cela, tu peux utiliser le Pattern Mediator ou déléguer la logique métier à des Processeurs (ou Services) dédiés.
Voici comment "dégraisser" ton Store :
1. Extraire la logique métier dans des "Handlers"
Au lieu de mettre les méthodes UpdateMarks, LoadCheck, et CreateDomains dans le Store, crée des classes de logique pure.

internal class MarksLoader
{
    // On injecte uniquement ce dont on a besoin
    public async Task RefreshMarksAsync(
        MarksManager manager, 
        NavigationState nav, 
        LibraryState lib, 
        CancellationToken ct)
    {
        var selected = nav.SelectedFolders.FirstOrDefault();
        if (selected == null) return;

        var results = await Task.Run(() => manager.MarksConnector.FromFolder(selected.Folder), ct);
        
        // On met à jour l'état via des méthodes internal
        lib.SetMarks(results); 
    }
}

2. Utiliser le Store comme un simple "Point d'ancrage"
Le Store ne contient plus la logique, il ne fait que brancher les composants entre eux.

internal sealed class AppDatasServices : ReactiveObject
{
    // 1. Les États (Data uniquement)
    public NavigationState Nav { get; } = new();
    public LibraryState Lib { get; } = new();

    // 2. Les Logiques (Actions uniquement)
    private readonly MarksLoader _marksLoader = new();

    private AppDatasServices()
    {
        // On délègue l'orchestration à ReactiveUI
        this.WhenAnyValue(x => x.Nav.SelectedFolders)
            .Select(_ => Nav.SelectedFolders.ObserveCollectionChanges())
            .Switch()
            .Subscribe(async _ => await _marksLoader.RefreshMarksAsync(MarkManager, Nav, Lib, _cts.Token));
    }
}

Pourquoi c'est plus propre ?

* Fichiers courts : Ton Store fait 50 lignes, ton MarksLoader en fait 50, etc.
* Testabilité : Tu peux tester MarksLoader indépendamment de l'interface graphique.
* Réutilisabilité : Si tu as besoin de rafraîchir les données depuis un autre endroit, tu appelles le même loader.

En résumé pour ton architecture :

   1. State (Nav/Lib) : Contient uniquement les données (ObservableCollections).
   2. Logic (Loaders/Services) : Contient les Task.Run, les algorithmes et les appels API.
   3. Store (AppDatasServices) : Contient les instances et fait le "câblage" (Subscribes).

------------------------------
Pour éviter que cette séparation ne devienne trop complexe, on peut choisir une direction :

* Veux-tu voir comment organiser tes dossiers pour séparer proprement Logic, State et Store ?
* As-tu besoin d'un exemple sur la gestion des CancellationToken partagés entre ces services pour éviter les collisions de chargement ?
* Souhaites-tu simplifier encore plus le Store en utilisant un Bus d'événements (MessageBus) ?


*/