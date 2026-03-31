using System.Collections.Generic;
using System.Collections.ObjectModel;

using WebMarks.Models;
using WebMarks.Services.MarksManagers;
using WebMarks.Services.Managers.FFox;
using System.Linq;
using System;
using WebMarks.Services.MarksManagers.FFox.Connectors;
using WebMarks.ViewModels.Componments;

namespace WebMarks.Services;

internal class FFoxManager : MarksManager, IDisposable
{
    private FFoxDb? _db;
    private IFoldersConnector _folders;
    private IMarksConnector _marks;
    private IDomainsConnector _domains;


    public override string TypeManager => "Mozilla - Firefox";
    public override string FilePath => _db?.File ?? "";
    public override string FileName => System.IO.Path.GetFileNameWithoutExtension(_db?.File ?? "");
    public override bool IsOpen => _db?.IsConnected ?? false;
    public override IMarksConnector MarksConnector => _marks;
    public override IFoldersConnector FoldersConnector => _folders;
    public override IDomainsConnector DomainsConnector => _domains;


    public FFoxManager() : base()
    {
        _db = new();
        _folders = new FolderConnector(_db);
        _marks = new MarksConnector(_db);
        _domains = new DomainConnector(_db);
    }

    public override bool OpenFile(string filaPath)
    {
        if (_db?.IsConnected ?? false)
            _db.CloseAll();

        _db ??= new();
        _db.TryConnectWithoutCreate(filaPath);

        _folders = new FolderConnector(_db);
        _marks = new MarksConnector(_db);
        _domains = new DomainConnector(_db);

        return _db.IsConnected;
    }

    public override ObservableCollection<FolderTreenodeItem> CreateStructure()
    {
        var folders = _folders.GetDirectoriesWithCount()
                                    .OrderBy(x => x.ParentId)
                                    .ToList();

        if (folders.Count == 0) return [];

        var dic = new Dictionary<int, FolderTreenodeItem>();
        var roots = new ObservableCollection<FolderTreenodeItem>();

        foreach (Folder d in folders)
        {
            var tn = new FolderTreenodeItem(d);
            dic[d.Id] = tn;

            if (dic.TryGetValue(d.ParentId, out FolderTreenodeItem? parent))
                parent.Children.Add(tn);
            else
                roots.Add(tn);
        }

        return roots;
    }

    internal override void Search(string search)
    { } //FIXME : à implémenter


    public override void Close()
        => _db?.CloseConnection();

    public void Dispose()
    {
        Close();
        _db?.Dispose();
        _db = null;
    }

}
