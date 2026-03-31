using System;
using System.Diagnostics;

using WebMarks.Helpers;

namespace WebMarks.Services;

public interface IProgressReporter
{
    ITimeEstimator? Estimator { get; set; }
    int Total { get; set; }
    int ActualStep { get; set; }
}

public class ProgressReporter : IProgressReporter
{
    #region Singelton - thread-safe whithout lock

    private static readonly Lazy<ProgressReporter> lazy = new(() => new());

    public static ProgressReporter Instance { get { return lazy.Value; } }

    public ITimeEstimator? Estimator { get; set; }
    public int Total { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
    public int ActualStep { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    public ProgressReporter()
    {
    }

    private void InitObserver()
    {
    }

    #endregion
}





























/// <summary>
/// Définit un contrat permettant d'estimer la durée restante
/// d'une opération en fonction de sa progression.
/// </summary>
public interface ITimeEstimator
{
    /// <summary>
    /// Démarre la mesure du temps.
    /// </summary>
    void Start();

    /// <summary>
    /// Réinitialise l'estimation du temps.
    /// </summary>
    void Reset();

    /// <summary>
    /// Calcule le temps restant estimé.
    /// </summary>
    /// <param name="actualStep">Étape actuelle.</param>
    /// <param name="totalSteps">Nombre total d'étapes.</param>
    /// <returns>Le temps restant estimé ou <c>null</c> si non calculable.</returns>
    TimeSpan? EstimateRemaining(int actualStep, int totalSteps);
}

/// <summary>
/// Définit un contrat permettant de suivre la progression
/// d'une opération composée de plusieurs étapes.
/// </summary>
public interface IProgressReporter_GPT
{
    /// <summary>
    /// Obtient ou définit l'estimateur de temps utilisé
    /// pour calculer le temps restant.
    /// </summary>
    ITimeEstimator? Estimator { get; set; }

    /// <summary>
    /// Nombre total d'étapes de l'opération.
    /// </summary>
    int Total { get; set; }

    /// <summary>
    /// Étape actuellement exécutée.
    /// </summary>
    int ActualStep { get; set; }

    /// <summary>
    /// Obtient le pourcentage de progression.
    /// </summary>
    double Progress { get; }

    /// <summary>
    /// Incrémente la progression d'une étape.
    /// </summary>
    void Increment();

    /// <summary>
    /// Réinitialise la progression.
    /// </summary>
    void Reset();
}

/// <summary>
/// Implémentation simple d'un estimateur de temps basé
/// sur la durée moyenne des étapes exécutées.
/// </summary>
public class TimeEstimator : ITimeEstimator
{
    private readonly Stopwatch _watch = new();

    public void Start()
    {
        if (!_watch.IsRunning)
            _watch.Start();
    }

    public void Reset()
    {
        _watch.Reset();
    }

    public TimeSpan? EstimateRemaining(int actualStep, int totalSteps)
    {
        if (actualStep <= 0 || totalSteps <= 0)
            return null;

        var elapsed = _watch.Elapsed;

        double avgStepTime = elapsed.TotalSeconds / actualStep;

        int remainingSteps = totalSteps - actualStep;

        return TimeSpan.FromSeconds(avgStepTime * remainingSteps);
    }

    internal void AddPas()
    {
        //FIXME : à implémenter
    }
}

/// <summary>
/// Implémentation standard de <see cref="IProgressReporter"/>.
/// Permet de suivre la progression et d'estimer le temps restant.
/// </summary>
public class ProgressReporter_GPT : IProgressReporter
{
    public ITimeEstimator? Estimator { get; set; }

    public int Total { get; set; }

    public int ActualStep { get; set; }

    /// <summary>
    /// Pourcentage de progression entre 0 et 1.
    /// </summary>
    public double Progress
        => Total == 0 ? 0 : (double)ActualStep / Total;

    public void Increment()
    {
        ActualStep++;

        Estimator?.Start();
    }

    public void Reset()
    {
        ActualStep = 0;
        Estimator?.Reset();
    }


    /*
    EVO : 
    événement ProgressChanged
    vitesse (items/sec)
    ETA automatique
    thread-safe
    */
}