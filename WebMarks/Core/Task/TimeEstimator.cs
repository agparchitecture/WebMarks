using System;
using ReactiveUI;

namespace WebMarks.Helpers;

public interface ITimeEstimator
{

}

public enum GetEstimateFrom
{
    demarrage,
    dureeestimee,
    dureerestante,
    finestimee,
    dureetotale
}

public class TimeEstimator : ReactiveObject, ITimeEstimator
{
    private bool _start = false;
    private int _nbPasTotal = 0;
    private int _pasActuel = 0;
    private DateTime _demarrage = new();
    private TimeSpan _dureeEstimee = new(0);
    private DateTime _fin = new DateTime();



    public bool Started { get => _start; private set => this.RaiseAndSetIfChanged(ref _start, value); }

    public int NbPasTotal
    {
        get => _nbPasTotal;
        set
        {
            if (_start == true)
                throw new Exception("NbPasTotal ne peut être modifié en cours de traitement");

            if (value >= 0)
                _nbPasTotal = value;
            else
                throw new ArgumentException("Le nombre de pas doit être supérieur ou égal à zéro");
        }
    }

    public int PasActuel
    {
        get => _pasActuel;
        set
        {
            if (_start == true)
                throw new Exception("NbPasTotal ne peut être modifié en cours de traitement");

            if (value >= 0 && value <= _nbPasTotal)
                _pasActuel = value;
            else
                throw new ArgumentException("Le nombre doit être compris entre 0 et le nombre de pas total");
        }
    }

    public int Percent
    {
        get { return (int)((_pasActuel / _nbPasTotal) * 100); }
    }

    public TimeSpan DureeEstimee
    {
        get => _dureeEstimee;
    }

    public DateTime FinEstimeets
    {
        get => _demarrage + _dureeEstimee;
    }

    public TimeSpan DureeRestante
    {
        get { return ((_demarrage + _dureeEstimee) - DateTime.Now); }
    }

    public TimeSpan DureeTraitement
    {
        get
        {
            if (_fin == new DateTime())
                return DateTime.Now - _demarrage;
            else
                return _fin - _demarrage;
        }
    }



    public TimeEstimator()
    { }

    public TimeEstimator(int nbpas)
    {
        NbPasTotal = nbpas;
    }



    public void start()
    {
        _demarrage = DateTime.Now;
        _start = true;
    }

    public void AddPas() //TODO: ajouter un chrono pour calul pas le plus long, le plus rapide, ... pour adapter fin traitement....
    {
        if (_start == false)
            throw new Exception("Le pas ne peut être incrémenter : démmarage non effectué");

        _pasActuel++;

        if (_pasActuel == 0)
            _dureeEstimee = new TimeSpan(0);

        TimeSpan ts = DateTime.Now - _demarrage;
        int dureeEstimee = (int)((ts.TotalMilliseconds / _pasActuel) * NbPasTotal);

        _dureeEstimee = new TimeSpan(0, 0, 0, 0, dureeEstimee);
    }

    public void Pause()
    { }

    public void Resume()
    { }

    public void Stop()
    {
        _start = false;
        _fin = DateTime.Now;
    }

    public void Reset(int nbpasTotal = 0)
    {
        if (_start == true)
            throw new Exception("Ne peut être reseté si en cours");

        _nbPasTotal = 0;
        _pasActuel = nbpasTotal;
        _demarrage = new DateTime();
        _dureeEstimee = new TimeSpan(0);
        _fin = new DateTime();
    }

    public string TimeToString(GetEstimateFrom time = GetEstimateFrom.dureerestante)//TODO: a completer
    {
        switch (time)
        {
            case GetEstimateFrom.demarrage:
                break;

            case GetEstimateFrom.dureeestimee:
                return TimeSpanTostring(_dureeEstimee);

            case GetEstimateFrom.dureerestante:
                return TimeSpanTostring(DureeRestante);

            case GetEstimateFrom.dureetotale:
                return TimeSpanTostring(DureeTraitement);

            case GetEstimateFrom.finestimee:
                break;
        }

        return "not implemented";
    }


    public static string TimeSpanTostring(TimeSpan ts)
    {
        string ret = "";

        if (ts.Days != 0)
            ret += ts.Days + " Jours ";

        if (ts.Hours != 0)
            ret += ts.Hours + " Heures ";

        if (ts.Minutes != 0)
            ret += ts.Minutes + " Minutes ";

        if (ts.Seconds != 0)
            ret += ts.Seconds + " secondes";

        if (ret == "")
            ret += "indeterminé";

        return ret;
    }

    public static string DateTimeToString(DateTime dt) //TODO: a faire
    {
        return "";
    }

}

/*using ReactiveUI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

public class TimeEstimator : ReactiveObject
{
    private bool _started;
    private bool _paused;

    private int _totalSteps;
    private int _currentStep;

    private DateTime _startTime;
    private DateTime _endTime;

    private Stopwatch _stepWatch = new();

    private TimeSpan _estimatedDuration = TimeSpan.Zero;

    private readonly Queue<double> _lastSteps = new();
    private const int MovingAverageWindow = 10;

    public bool Started
    {
        get => _started;
        private set => this.RaiseAndSetIfChanged(ref _started, value);
    }

    public bool Paused
    {
        get => _paused;
        private set => this.RaiseAndSetIfChanged(ref _paused, value);
    }

    public int TotalSteps
    {
        get => _totalSteps;
        set
        {
            if (Started)
                throw new InvalidOperationException("Impossible de modifier TotalSteps pendant le traitement");

            this.RaiseAndSetIfChanged(ref _totalSteps, value);
        }
    }

    public int CurrentStep
    {
        get => _currentStep;
        private set
        {
            this.RaiseAndSetIfChanged(ref _currentStep, value);
            this.RaisePropertyChanged(nameof(Percent));
        }
    }

    public int Percent
    {
        get
        {
            if (TotalSteps == 0)
                return 0;

            return (int)((double)CurrentStep / TotalSteps * 100);
        }
    }

    public TimeSpan EstimatedDuration
    {
        get => _estimatedDuration;
        private set => this.RaiseAndSetIfChanged(ref _estimatedDuration, value);
    }

    public DateTime EstimatedEnd
    {
        get => _startTime + EstimatedDuration;
    }

    public TimeSpan Remaining
    {
        get
        {
            if (!Started)
                return TimeSpan.Zero;

            return EstimatedEnd - DateTime.UtcNow;
        }
    }

    public TimeSpan Elapsed
    {
        get
        {
            if (!Started)
                return TimeSpan.Zero;

            if (_endTime == default)
                return DateTime.UtcNow - _startTime;

            return _endTime - _startTime;
        }
    }

    public TimeSpan FastestStep { get; private set; } = TimeSpan.MaxValue;

    public TimeSpan SlowestStep { get; private set; } = TimeSpan.Zero;

    public double AverageStepMs => _lastSteps.Count == 0 ? 0 : _lastSteps.Average();

    public double StepsPerSecond => AverageStepMs == 0 ? 0 : 1000 / AverageStepMs;

    public TimeEstimator()
    {
    }

    public TimeEstimator(int totalSteps)
    {
        TotalSteps = totalSteps;
    }

    public void Start()
    {
        if (Started)
            throw new InvalidOperationException("Déjà démarré");

        _startTime = DateTime.UtcNow;

        _stepWatch.Restart();

        Started = true;
        Paused = false;
    }

    public void AddStep()
    {
        if (!Started || Paused)
            throw new InvalidOperationException("Le traitement n'est pas actif");

        CurrentStep++;

        var stepDuration = _stepWatch.Elapsed;
        _stepWatch.Restart();

        UpdateStats(stepDuration);

        UpdateEstimation();

        if (CurrentStep >= TotalSteps)
            Stop();
    }

    private void UpdateStats(TimeSpan step)
    {
        if (step < FastestStep)
            FastestStep = step;

        if (step > SlowestStep)
            SlowestStep = step;

        _lastSteps.Enqueue(step.TotalMilliseconds);

        if (_lastSteps.Count > MovingAverageWindow)
            _lastSteps.Dequeue();
    }

    private void UpdateEstimation()
    {
        if (_lastSteps.Count == 0)
            return;

        double avg = _lastSteps.Average();

        int remainingSteps = TotalSteps - CurrentStep;

        var remainingMs = avg * remainingSteps;

        EstimatedDuration = (DateTime.UtcNow - _startTime)
            + TimeSpan.FromMilliseconds(remainingMs);

        this.RaisePropertyChanged(nameof(Remaining));
        this.RaisePropertyChanged(nameof(EstimatedEnd));
    }

    public void Pause()
    {
        if (!Started || Paused)
            return;

        _stepWatch.Stop();

        Paused = true;
    }

    public void Resume()
    {
        if (!Paused)
            return;

        _stepWatch.Start();

        Paused = false;
    }

    public void Stop()
    {
        if (!Started)
            return;

        _endTime = DateTime.UtcNow;

        _stepWatch.Stop();

        Started = false;
    }

    public void Reset(int totalSteps = 0)
    {
        if (Started)
            throw new InvalidOperationException("Impossible de reset pendant le traitement");

        TotalSteps = totalSteps;
        CurrentStep = 0;

        _startTime = default;
        _endTime = default;

        _lastSteps.Clear();

        FastestStep = TimeSpan.MaxValue;
        SlowestStep = TimeSpan.Zero;

        EstimatedDuration = TimeSpan.Zero;
    }

    public static string TimeSpanToString(TimeSpan ts)
    {
        if (ts <= TimeSpan.Zero)
            return "indéterminé";

        List<string> parts = new();

        if (ts.Days > 0) parts.Add($"{ts.Days} jours");
        if (ts.Hours > 0) parts.Add($"{ts.Hours} heures");
        if (ts.Minutes > 0) parts.Add($"{ts.Minutes} minutes");
        if (ts.Seconds > 0) parts.Add($"{ts.Seconds} secondes");

        return string.Join(" ", parts);
    }
}*/