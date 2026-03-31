using System.Collections.ObjectModel;
using System;
using ReactiveUI;
using Microsoft.Data.Sqlite;

namespace WebMarks.Core.SQLite;


/// <summary>
/// Gère l'historique des requêtes et des erreurs pour les opérations SQLite.
/// Cette classe est thread-safe pour les mises à jour d'interface utilisateur sous Avalonia.
/// </summary>
public class SQLiteHistory : ReactiveObject
{
    private readonly ObservableCollection<string> _errors = [];
    private readonly ObservableCollection<SQLiteHistoryEntry> _history = [];
    private readonly object _syncLock = new(); // L'objet de verrouillage

    /// <summary>
    /// Obtient une vue en lecture seule de la liste des erreurs rencontrées.
    /// </summary>
    public ReadOnlyObservableCollection<string> Errors { get; }
    /// <summary>
    /// Obtient une vue en lecture seule de l'historique des requêtes exécutées.
    /// </summary>
    public ReadOnlyObservableCollection<SQLiteHistoryEntry> History { get; }

    /// <summary>
    /// Obtient ou définit le nombre maximum d'erreurs conservées en mémoire (défaut: 50).
    /// </summary>
    public int MaxErrors { get; set; } = 50;
    /// <summary>
    /// Obtient ou définit le nombre maximum de requêtes conservées dans l'historique (défaut: 50).
    /// </summary>
    public int MaxHistory { get; set; } = 50;

    /// <summary>
    /// Obtient la dernière erreur enregistrée ou null si aucune erreur n'est présente.
    /// </summary>
    public string LastError => _errors.Count > 0 ? _errors[^1] : string.Empty;
    /// <summary>
    /// Obtient le nombre total d'entrées dans l'historique des requêtes.
    /// </summary>
    public int HistoryLength => _history.Count;

    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="SQLiteHistory"/>.
    /// </summary>
    public SQLiteHistory()
    {
        Errors = new ReadOnlyObservableCollection<string>(_errors);
        History = new ReadOnlyObservableCollection<SQLiteHistoryEntry>(_history);
    }

    /// <summary>
    /// Ajoute une erreur à l'historique de manière thread-safe.
    /// </summary>
    /// <param name="error">Le message d'erreur ou le log d'exception.</param>
    public void AddError(string error)
    {
        lock (_syncLock)
        {
            if (MaxErrors > 0 && _errors.Count >= MaxErrors)
                _errors.RemoveAt(0);

            _errors.Add(error);

            // On notifie ReactiveUI du changement
            this.RaisePropertyChanged(nameof(LastError));
        }
    }

    /// <summary>
    /// Ajoute une trace de requête à l'historique de manière thread-safe.
    /// </summary>
    /// <param name="req">Le texte SQL de la requête.</param>
    /// <param name="success">Le statut de réussite.</param>
    /// <param name="durationMs">La durée d'exécution en millisecondes.</param>
    public void AddHistory(string req, bool success, long durationMs)
    {
        double secondes = durationMs / 1000.0;
        var entry = new SQLiteHistoryEntry(req, success, secondes, DateTime.Now);

        lock (_syncLock)
        {
            if (MaxHistory > 0 && _history.Count >= MaxHistory)
                _history.RemoveAt(0);

            _history.Add(entry);

            this.RaisePropertyChanged(nameof(HistoryLength));
        }
    }

    /// <summary>
    /// Réinitialise l'historique des requêtes et la liste des erreurs.
    /// </summary>
    public void Clear()
    {
        lock (_syncLock)
        {
            _errors.Clear();
            _history.Clear();
            this.RaisePropertyChanged(nameof(LastError));
            this.RaisePropertyChanged(nameof(HistoryLength));
        }
    }
}


/*using System.Collections.ObjectModel;
using System.Collections.Concurrent;
using System;
using ReactiveUI;
using Microsoft.Data.Sqlite;
using System.Threading;

namespace WebMarks.Core.SQLite;

public class SQLiteHistory : ReactiveObject
{
    // Files d'attente thread-safe pour accumuler les données sans bloquer les calculs
    private readonly ConcurrentQueue<string> _errorQueue = new();
    private readonly ConcurrentQueue<SQLiteHistoryEntry> _historyQueue = new();

    // Collections pour l'UI (ne seront modifiées que via ProcessUpdates)
    private readonly ObservableCollection<string> _errors = [];
    private readonly ObservableCollection<SQLiteHistoryEntry> _history = [];

    public ReadOnlyObservableCollection<string> Errors { get; }
    public ReadOnlyObservableCollection<SQLiteHistoryEntry> History { get; }

    public int MaxErrors { get; set; } = 50;
    public int MaxHistory { get; set; } = 50;
    public string LastError => _errors.Count > 0 ? _errors[^1] : string.Empty;
    public int HistoryLength => _history.Count;

    public SQLiteHistory()
    {
        Errors = new ReadOnlyObservableCollection<string>(_errors);
        History = new ReadOnlyObservableCollection<SQLiteHistoryEntry>(_history);
    }

    /// <summary>
    /// Ajoute une erreur (Ultra-rapide, ne bloque jamais l'appelant)
    /// </summary>
    public void AddError(string error)
    {
        _errorQueue.Enqueue(error);
        RefreshUI();
    }

    /// <summary>
    /// Ajoute une trace (Ultra-rapide, ne bloque jamais l'appelant)
    /// </summary>
    public void AddHistory(string req, bool success, long durationMs)
    {
        // Filtrage simple (FIXME : évite de log les requêtes système répétitives)
        if (req.StartsWith("SELECT count", StringComparison.OrdinalIgnoreCase)) return;

        double secondes = durationMs / 1000.0;
        _historyQueue.Enqueue(new SQLiteHistoryEntry(req, success, secondes, DateTime.Now));
        RefreshUI();
    }

    /// <summary>
    /// Transfère les données des queues vers les collections Observables.
    /// Cette méthode doit idéalement être appelée sur le Thread UI.
    /// </summary>
    public void RefreshUI()
    {
        // Si vous utilisez Avalonia, vous pouvez appeler cette méthode via 
        // Dispatcher.UIThread.Post(RefreshUI) ou laisser l'UI s'en charger.
        
        while (_errorQueue.TryDequeue(out var error))
        {
            if (MaxErrors > 0 && _errors.Count >= MaxErrors) _errors.RemoveAt(0);
            _errors.Add(error);
            this.RaisePropertyChanged(nameof(LastError));
        }

        while (_historyQueue.TryDequeue(out var entry))
        {
            if (MaxHistory > 0 && _history.Count >= MaxHistory) _history.RemoveAt(0);
            _history.Add(entry);
            this.RaisePropertyChanged(nameof(HistoryLength));
        }
    }

    public void Clear()
    {
        // On vide les queues et les collections
        while (_errorQueue.TryDequeue(out _));
        while (_historyQueue.TryDequeue(out _));
        
        _errors.Clear();
        _history.Clear();
        this.RaisePropertyChanged(nameof(LastError));
        this.RaisePropertyChanged(nameof(HistoryLength));
    }
}*/