using System;
using System.Collections.Generic;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading;
using System.Threading.Tasks;

using DynamicData;

using ReactiveUI;

namespace WebMarks.Core.TaskProedure;


internal class BackgroundProcessor<T> : ReactiveObject, IDisposable /*where T : class, struct*/ 
{
    // EVO
    // Ajouter possibilité de passer des element cours de traitement.
    // Logger erreur + retourner item avec progress

    private Subject<ProgressInfo> _progressSubject = new();
    private readonly BehaviorSubject<IObservable<ProgressInfo>> _progressSource;
    private CancellationTokenSource _cts = new();
    private TaskCompletionSource<bool> _pauseTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _runGeneration = 0;
    private bool _isBusy, _isPaused;
    private int _maxDegreeOfParallelism = 10; //TODO : à définir suivant les options et constructeur
    private readonly Func<T, CancellationToken, Task> _executeItem;




    public int MaxDegreeOfParallelism
    {
        get => _maxDegreeOfParallelism;
        set => this.RaiseAndSetIfChanged(ref _maxDegreeOfParallelism, value);
    }

    public Action? OnStarted { get; set; }
    public Action? OnFinished { get; set; }

    public bool IsPaused { get => _isPaused; private set => this.RaiseAndSetIfChanged(ref _isPaused, value); }
    public bool IsBusy { get => _isBusy; private set => this.RaiseAndSetIfChanged(ref _isBusy, value); }
    public IObservable<ProgressInfo> Progress => _progressSource.Switch();


    public BackgroundProcessor(Func<T, CancellationToken, Task> executeItem)
    {
        _executeItem = executeItem;
        _pauseTcs.TrySetResult(true);
        _progressSource = new BehaviorSubject<IObservable<ProgressInfo>>(_progressSubject.AsObservable());
    }



    private async Task ProcessParallelAsync(List<T> items)
    {
        var generation = Interlocked.Increment(ref _runGeneration);
        InitRun();

        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = MaxDegreeOfParallelism,
            CancellationToken = _cts.Token
        };

        int localCounter = 0;

        try
        {
            await Parallel.ForEachAsync(items, options, async (item, ct) =>
            {
                try
                {
                    await _pauseTcs.Task.WaitAsync(ct);
                    await _executeItem(item, ct);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex) {  Dbug.Exception(ex); } //⚠️ L'item a planté
                finally
                {
                    // 4. Progression (on incrémente même si l'item a échoué 
                    // pour que la barre de progression atteigne 100%)
                    var current = Interlocked.Increment(ref localCounter);
                    _progressSubject.OnNext(new ProgressInfo(current, items.Count));
                }
            });
        }
        catch (OperationCanceledException) { Dbug.UserCanceled(); throw; } // TODO: log Annulation globale par l'utilisateur
        catch (Exception ex) { Dbug.Exception(ex); }
        finally { if (generation == _runGeneration) EndRun(); }
    }


    private void InitRun()
    {
        _cts = new();

        // Reset du flux de progression
        _progressSubject = new Subject<ProgressInfo>();
        _progressSource.OnNext(_progressSubject.AsObservable());

        // Reset - Pause
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        tcs.TrySetResult(true);
        Interlocked.Exchange(ref _pauseTcs, tcs);

        IsPaused = false;
        IsBusy = true;
        OnStarted?.Invoke();
    }

    private void EndRun()
    {
        _progressSubject.OnCompleted();
        IsBusy = false;
        IsPaused = false;
        OnFinished?.Invoke();
    }



    public void Start(IEnumerable<T> items)
        => _ = ProcessParallelAsync([.. items]);

    public void Pause()
    {
        if (!IsBusy || IsPaused) return;
        IsPaused = true;
        Interlocked.Exchange(ref _pauseTcs, new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously));
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        _pauseTcs.TrySetResult(true);
    }

    public void Cancel() => _cts.Cancel();



    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
        _progressSubject.Dispose();
        _progressSource.Dispose();
    }

}

/*
1. _pauseTcs pas initialisé en "play" de façon cohérente
Dans le constructeur, tu fais :
_pauseTcs = new(...);
_pauseTcs.TrySetResult(true); // ok
C'est bien, mais c'est dupliqué avec InitRun(). Tu peux simplifier en extrayant une factory :
csharp
private static TaskCompletionSource<bool> CreateResolvedTcs() 
{
    var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    tcs.TrySetResult(true);
    return tcs;
}
Et l'utiliser partout :
_pauseTcs = CreateResolvedTcs();          // constructeur
Interlocked.Exchange(ref _pauseTcs, CreateResolvedTcs()); // InitRun

2. _cts jamais disposé entre les runs
private void InitRun()
{
    _cts = new(); // ← l'ancien _cts est perdu sans être disposé
private void InitRun()
{
    var old = _cts;
    _cts = new();
    old.Dispose(); // ✅

3. TotalToProcess vs items.Count dans ProcessParallelAsync
csharpProgressPercentage = (double)current / items.Count * 100;
_progressSubject.OnNext(new ProgressInfo(current, items.Count));
items.Count est le snapshot figé au Start(). Si tu veux cohérence avec TotalToProcess (qui reflète _sourceList.Count en temps réel), utilise TotalToProcess — ou documente que les deux peuvent diverger intentionnellement.

4. Petit risque dans Pause() — race condition lecture/écriture _pauseTcs
csharppublic void Resume()
{
    if (!IsPaused) return;
    IsPaused = false;
    _pauseTcs.TrySetResult(true); // ← lit _pauseTcs sans Interlocked
}
Si Pause() est appelé depuis un autre thread simultanément, _pauseTcs peut avoir été remplacé par Interlocked.Exchange entre la lecture et le TrySetResult. Pour être rigoureux :
csharppublic void Resume()
{
    if (!IsPaused) return;
    IsPaused = false;
    Interlocked.CompareExchange(ref _pauseTcs, null, null)?.TrySetResult(true); // lit atomiquement
}
Ou plus lisiblement :
csharpvar tcs = Volatile.Read(ref _pauseTcs);
tcs.TrySetResult(true);

Résumé — tout est fonctionnel, ce sont des finitions :
#ObservationSévérité1Factory CreateResolvedTcs()🟢 Lisibilité2_cts non disposé entre runs🟡 Fuite mémoire légère3items.Count vs TotalToProcess🟢 Cohérence documentaire4Resume() lecture non-atomique de _pauseTcs🟡 Race condition théorique*/


/*Actuellement — comportement en cas d'erreur sur un item
L'exception est silencieusement avalée par le catch vide dans la lambda. Les autres items continuent. Task.WhenAll ne verra jamais l'exception. C'est un comportement "best effort" non documenté.

Solution propre — capturer les erreurs par item sans stopper les autres :
csharpprivate record ItemError(T Item, Exception Exception);

private async Task ProcessParallelAsync(List<T> items)
{
    var generation = Interlocked.Increment(ref _runGeneration);
    InitRun();

    using var semaphore = new SemaphoreSlim(MaxDegreeOfParallelism);
    int localCounter = 0;
    var errors = new ConcurrentBag<ItemError>(); // ✅ thread-safe

    var tasks = items.Select(async item =>
    {
        bool acquired = false;
        try
        {
            await semaphore.WaitAsync(_cts.Token);
            acquired = true;

            await Volatile.Read(ref _pauseTcs).Task.WaitAsync(_cts.Token);

            bool skip;
            lock (_skipLock) { skip = _itemsToSkip.Contains(item); }
            if (skip || _cts.Token.IsCancellationRequested) return;

            await _executeItem(item, _cts.Token);

            var current = Interlocked.Increment(ref localCounter);
            ProcessedCount = current;
            ProgressPercentage = (double)current / items.Count * 100;
            _progressSubject.OnNext(new ProgressInfo(current, items.Count));
        }
        catch (OperationCanceledException) { 
// normal
}
        catch (Exception ex)
        {
            errors.Add(new ItemError(item, ex));         // ✅ on capture
_itemErrorSubject.OnNext(new ItemError(item, ex)); // ✅ on notifie en temps réel
        }
        finally
        {
    if (acquired) semaphore.Release();
}
    });

try { await Task.WhenAll(tasks); }
finally
{
    if (generation == _runGeneration) EndRun(errors);
}
}

Logger en temps réel via un Subject dédié :
csharpprivate readonly Subject<ItemError> _itemErrorSubject = new();
public IObservable<ItemError> ItemErrors => _itemErrorSubject.AsObservable();
L'appelant s'abonne simplement :
csharpprocessor.ItemErrors.Subscribe(e =>
    logger.LogError(e.Exception, "Erreur sur item {Item}", e.Item));

Notifier le résumé final dans EndRun :
csharpprivate void EndRun(IReadOnlyCollection<ItemError>? errors = null)
{
    lock (_skipLock) { _itemsToSkip.Clear(); }
    _progressSubject.OnCompleted();
IsBusy = false;
IsPaused = false;
OnFinished?.Invoke();

if (errors?.Count > 0)
    OnError?.Invoke(errors); // ✅ résumé de toutes les erreurs
}

public Action<IReadOnlyCollection<ItemError>>? OnError { get; set; }

Si tu veux stopper tout le traitement sur la première erreur — différent du comportement actuel — il suffit d'appeler _cts.Cancel() dans le catch :
csharpcatch (Exception ex)
{
    errors.Add(new ItemError(item, ex));
_cts.Cancel(); // ✅ annule tous les autres items en cours
}

Résumé des comportements possibles :
ComportementCommentContinuer malgré l'erreurcatch par item + ConcurrentBag ✅ (recommandé)Stopper tout sur 1ère erreur_cts.Cancel() dans le catchLogger en temps réelSubject<ItemError>Résumé en fin de runOnError callback dans EndRun*/