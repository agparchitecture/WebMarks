using System;
using System.Collections.ObjectModel;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using ReactiveUI;
using WebMarks.ViewModels.Componments;

namespace WebMarks.ViewModels;

public class TreeDirViewModel : DatasViewModelBase
{
    private ObservableCollection<FolderTreenodeItem> _structure = [];


    public ObservableCollection<FolderTreenodeItem> Structure
    {
        get => _structure;
        private set => this.RaiseAndSetIfChanged(ref _structure, value);
    }

    public ObservableCollection<FolderTreenodeItem> SelectedFolders => Store.Selections.SelectedFolders;



    public TreeDirViewModel() : base()
    {
        // On écoute le changement de MarksManager dans le Store
        //FIXME : écouter directement la structure dans le manager

        Store.WhenAnyValue(x => x.MarkManager)
             .Where(m => m != null)
             .Subscribe(manager =>
             {
                 _structure.Clear();

                 if (manager is not null)
                     Structure = manager.CreateStructure() ?? [];
             })
             .DisposeWith(Disposables);
    }
}
