using System;
using System.Collections.Generic;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading;
using System.Threading.Tasks;
using ReactiveUI;
using WebMarks.Core.TaskProedure;
using WebMarks.Models;
using WebMarks.Services.Check;

namespace WebMarks.Services.Validator;


internal class UrlValidator : ReactiveObject
{
    //TODO : EVO
    // prévoir une interface vers le crawler pour possibilité d'options
    // voir comment conserver les valeur (mémoire) : stocker des objets UrlBase complets consomme de la mémoire. Si la liste devient énorme, envisage de ne stocker que les chaînes de caractères (URL) et de reconstruire les objets au moment du Start. 



    private CompositeDisposable _disposables = [];
    private BackgroundProcessor<UrlBase> _processor;
    private readonly CheckManager _checkManager;
    private Subject<ProgressInfo> _progressSubject = new();
    private readonly BehaviorSubject<IObservable<ProgressInfo>> _progressSource;
    private readonly Dictionary<string, UrlCheck> CheckInProgress = [];
    private readonly List<UrlBase> WaitingItem = [];


    public IObservable<ProgressInfo> Progress => _progressSource.Switch();
    public bool IsRunning => _processor.IsBusy;
    public bool IsPaused => _processor.IsPaused;


    public UrlValidator(CheckManager checkManager)
    {
        _checkManager = checkManager;
        _processor = new(ExecuteItemAsync)
        {
            OnStarted = OnStart,
            OnFinished = OnFinish
        };
        _progressSource = new BehaviorSubject<IObservable<ProgressInfo>>(_progressSubject.AsObservable());

        //Oberservers
        _processor.Progress
            .Subscribe(info =>
            {
                int total = CheckInProgress.Count;
                // Ce qui est fini = Total - (Ce qui attend en liste + Ce qui est encore dans le processeur)
                // info.Total - info.Current donne ce qu'il reste à faire dans le lot actuel
                int remainingInProcessor = info.Total - info.Current;
                int finished = total - WaitingItem.Count - remainingInProcessor;//FIXME : renvoit des valeurs négative

                _progressSubject.OnNext(new ProgressInfo(finished, total));
            })
            .DisposeWith(_disposables);
    }



    public void Pause() => _processor.Pause();
    public void Resume() => _processor.Resume();
    public void Cancel() => _processor.Cancel();



    private void OnStart() { }

    public void CheckUrls(IEnumerable<UrlBase> urls)
    {
        foreach (UrlBase u in urls)
        {
            u.Check ??= new();
            u.Check.State = CheckState.Waiting;

            CheckInProgress.TryAdd(u.Url, u.Check);
            WaitingItem.Add(u);
        }

        if (!_processor.IsBusy && WaitingItem.Count > 0)
            StartNextBatch();
    }

    private async Task ExecuteItemAsync(UrlBase url, CancellationToken ct)
    {
        url.Check ??= new UrlCheck();
        url.Check.State = CheckState.InProgress;

        try
        {
            UrlMetadata? meta = UrlMetadata.FromUrl(url.Url);

            if (meta is null || meta.HostInfo.IsSPecific || meta.HostInfo.IsDarkNet)
                url.Check = UrlCheck.BuildOnSpecific();
            else
            {
                UrlCheck temp = await UrlCrawler.CheckUrlAsync(url.Url, ct); //FIXME : depuis propriété de l'instance pour permettre le choix plus tard
                url.Check = temp;
                temp.State = CheckState.Finish;
            }

            _checkManager.UpsertCheck(url);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex) { Core.Dbug.Exception(ex); }
    }

    private void OnFinish()
    {
        if (WaitingItem.Count > 0)
            StartNextBatch();
        else
        {
            CheckInProgress.Clear();
            // Optionnel : envoyer un dernier progrès à 100% avant le reset ?
            _progressSubject.OnNext(new ProgressInfo(0, 0));
        }
    }

    private void StartNextBatch()
    {
        if (WaitingItem.Count == 0) return;

        var batchToRun = WaitingItem.ToArray();
        WaitingItem.Clear();

        _processor.Start(batchToRun);
    }

}


/*EVO : niveau senior : Thread safe avec lock et dispose pour la mémoire
internal class UrlValidator : ReactiveObject, IDisposable
{
    private readonly object _gate = new(); // Verrou pour le Thread-Safety
    private readonly CompositeDisposable _disposables = [];
    private readonly BackgroundProcessor<UrlBase> _processor;
    private readonly CheckManager _checkManager;
    
    private readonly Subject<ProgressInfo> _progressSubject = new();
    private readonly BehaviorSubject<IObservable<ProgressInfo>> _progressSource;
    
    private readonly Dictionary<string, UrlCheck> _checkInProgress = [];
    private readonly List<UrlBase> _waitingItems = [];

    public IObservable<ProgressInfo> Progress => _progressSource.Switch();
    public bool IsRunning => _processor.IsBusy;
    public bool IsPaused => _processor.IsPaused;

    public UrlValidator(CheckManager checkManager)
    {
        _checkManager = checkManager;
        _processor = new BackgroundProcessor<UrlBase>(ExecuteItemAsync)
        {
            OnStarted = () => { 
            // Log ou état 
            },
            OnFinished = OnFinish
        };

_progressSource = new BehaviorSubject<IObservable<ProgressInfo>>(_progressSubject.AsObservable());

// Calcul de progression globale sécurisé
_processor.Progress
    .Subscribe(info =>
    {
        lock (_gate)
        {
            int total = _checkInProgress.Count;
            if (total == 0) return;

            int remainingInProcessor = info.Total - info.Current;
            int finished = total - _waitingItems.Count - remainingInProcessor;

            _progressSubject.OnNext(new ProgressInfo(Math.Max(0, finished), total));
        }
    })
    .DisposeWith(_disposables);
    }

    public void CheckUrls(IEnumerable<UrlBase> urls)
{
    lock (_gate)
    {
        foreach (var u in urls)
        {
            (u.Check ??= new()).State = CheckState.Waiting;

            _checkInProgress.TryAdd(u.Url, u.Check);
            _waitingItems.Add(u);
        }

        if (!_processor.IsBusy && _waitingItems.Count > 0)
            StartNextBatch();
    }
}

private void StartNextBatch()
{
    // lock(_gate) est déjà acquis par l'appelant (CheckUrls ou OnFinish)
    if (_waitingItems.Count == 0) return;

    var batchToRun = _waitingItems.ToArray();
    _waitingItems.Clear();

    _processor.Start(batchToRun);
}

private async Task ExecuteItemAsync(UrlBase url, CancellationToken ct)
{
    // Vérification immédiate de l'annulation
    ct.ThrowIfCancellationRequested();

    url.Check ??= new UrlCheck();
    url.Check.State = CheckState.InProgress;

    try
    {
        UrlMetadata? meta = UrlMetadata.FromUrl(url.Url);

        if (meta is null || meta.HostInfo.IsSPecific || meta.HostInfo.IsDarkNet)
        {
            url.Check = UrlCheck.BuildOnSpecific();
        }
        else
        {
            // Passage du CancellationToken au crawler
            UrlCheck result = await UrlCrawler.CheckUrlAsync(url.Url, ct);
            url.Check = result;
            url.Check.State = CheckState.Finish;
        }

        _checkManager.UpsertCheck(url);
    }
    catch (OperationCanceledException)
    {
        // On laisse remonter pour que le processeur s'arrête
        throw;
    }
    catch (Exception ex)
    {
        WebMarks.Core.Dbug.Exception(ex);
    }
}

private void OnFinish()
{
    lock (_gate)
    {
        if (_waitingItems.Count > 0 && !_processor.IsCanceled)
        {
            StartNextBatch();
        }
        else
        {
            ResetInternalState();
        }
    }
}

private void ResetInternalState()
{
    // lock(_gate) supposé acquis
    _checkInProgress.Clear();
    _waitingItems.Clear();
    _progressSubject.OnNext(new ProgressInfo(0, 0));
}

public void Pause() => _processor.Pause();
public void Resume() => _processor.Resume();

public void Cancel()
{
    _processor.Cancel();
    lock (_gate)
    {
        ResetInternalState();
    }
}

public void Dispose()
{
    _disposables.Dispose();
    _progressSubject.Dispose();
    _progressSource.Dispose();
}
}
*/