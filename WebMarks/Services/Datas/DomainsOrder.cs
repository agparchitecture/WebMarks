using System;
using System.Collections.Generic;
using ReactiveUI;
using WebMarks.Models;

namespace WebMarks.Services.Datas;

public interface IDomainsOrderService
{
    string[] Keys { get; }
    bool IsAscending { get; set; }
    List<Domain> Sort(List<Domain> lst, string key, bool descend = true);
    bool AddSorter(string name, Func<List<Domain>, bool, List<Domain>> order);
    bool RemoveSorter(string name);
}


public class DomainsOrderService : ReactiveObject
{
    private bool _isAscending = true;
    private readonly Dictionary<string, IComparer<Domain>> _comparers;

    public DomainsOrderService()
    {
        _comparers = new Dictionary<string, IComparer<Domain>>
        {
            ["Aucun"] = Comparer<Domain>.Create((x, y) => 0), //FIXME : par position à faire ? sur domaine comment faire?

            ["Domaine"] = Comparer<Domain>.Create((x, y) =>
                string.Compare(HostInfo.CreateFromUrl(x?.Url).Domain, //FIXME : avec le null
                               HostInfo.CreateFromUrl(y?.Url).Domain,
                               StringComparison.OrdinalIgnoreCase)),

            ["Nombre"] = Comparer<Domain>.Create((x, y) =>
                (x?.Nb ?? 0).CompareTo(y?.Nb ?? 0)),

            ["Verification"] = Comparer<Domain>.Create((x, y) =>
                (x?.Check?.IsChecked ?? false).CompareTo(y?.Check?.IsChecked ?? false)),

            ["Code de retour"] = Comparer<Domain>.Create((x, y) =>
                (x?.Check?.ReturnCode ?? 0).CompareTo(y?.Check?.ReturnCode ?? 0)),

            ["Authorité"] = Comparer<Domain>.Create((x, y) => 0) //TODO : À implémenter selon ta logique
        };
    }

    public string[] Keys => [.. _comparers.Keys];

    public bool IsAscending
    {
        get => _isAscending;
        set => this.RaiseAndSetIfChanged(ref _isAscending, value);
    }

    /// <summary>
    /// Retourne un comparateur stable pour DynamicData.
    /// </summary>
    public IComparer<Domain> GetComparer(string key, bool ascending)
    {
        if (!_comparers.TryGetValue(key, out var baseComparer))
            baseComparer = _comparers["Aucun"];

        return Comparer<Domain>.Create((x, y) =>
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x == null) return 1;
            if (y == null) return -1;

            int result = baseComparer.Compare(x, y);
            return ascending ? result : -result;
        });
    }
}