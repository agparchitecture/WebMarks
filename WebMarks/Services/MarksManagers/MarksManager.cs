using System.Collections.ObjectModel;
using WebMarks.Models;
using WebMarks.ViewModels.Componments;

namespace WebMarks.Services.MarksManagers;


public abstract class MarksManager
{
    public abstract string FilePath { get; }
     public abstract string FileName { get; }

    public virtual string FileOpen { get; } = "";
    public virtual string TypeManager { get; } = "Unknown";
    public abstract bool IsOpen { get; }
    public abstract IMarksConnector MarksConnector { get; }
    public abstract IFoldersConnector FoldersConnector { get; }
    public abstract IDomainsConnector DomainsConnector { get; }


    public MarksManager()
    { }



    public abstract bool OpenFile(string filaPath);

    public abstract void Close();

    public abstract ObservableCollection<FolderTreenodeItem> CreateStructure();

    internal abstract void Search(string search);

}
