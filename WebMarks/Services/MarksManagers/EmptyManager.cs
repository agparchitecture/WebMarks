using System.Collections.Generic;
using System.Collections.ObjectModel;

using WebMarks.Models;
using WebMarks.Services.MarksManagers;
using WebMarks.ViewModels.Componments;

namespace WebMarks.Services;

internal class EmptyManager : MarksManager
{
    private class DefaultFoldersConnector : IFoldersConnector
    {
        public List<Folder> GetDirectoriesWithCount() => [];
    }
    private class DefaultDomainsConnector : IDomainsConnector
    {
        public static readonly DefaultDomainsConnector Instance = new();
    }
    private class DefaultMarksConnector : IMarksConnector
    {
        public List<Mark> FromFolder(Folder folder) => [];
        public List<Mark> FromFolders(IEnumerable<Folder> folder) => [];
        public List<Mark> FromDomain(Domain domain) => [];
        public List<Mark> Fromsearch(string search) => [];
    }
    private readonly ObservableCollection<FolderTreenodeItem> _structure = [];

    public ObservableCollection<FolderTreenodeItem> Structure => _structure;

    public override string TypeManager { get; } = "Empty manager";
    public override string FileName { get; } = "";
    public override string FilePath { get; } = "";
    public override bool IsOpen => false;

    public override IFoldersConnector FoldersConnector => new DefaultFoldersConnector();
    public override IDomainsConnector DomainsConnector => new DefaultDomainsConnector();
    public override IMarksConnector MarksConnector => new DefaultMarksConnector();


    public EmptyManager() { }

    public override void Close() { }

    public override bool OpenFile(string filaPath) => true;

    public override ObservableCollection<FolderTreenodeItem> CreateStructure()
        => [];



    internal override void Search(string search) { }

}
