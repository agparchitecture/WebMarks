using System.Reactive.Disposables;
using ReactiveUI;
using WebMarks.Services;
using WebMarks.Services.Datas;
using WebMarks.Services.Dialog;
using WebMarks.Services.Validator;

namespace WebMarks.ViewModels;

/// <summary>
/// Classe de base abstraite pour les ViewModels gérant des données, 
/// intégrant la gestion de la réactivité et l'accès aux services globaux.
/// </summary>
public abstract class DatasViewModelBase : ReactiveObject
{

    /// <summary>
    /// Conteneur regroupant les abonnements (subscriptions) à libérer 
    /// lors de la destruction ou du nettoyage du ViewModel.
    /// </summary>
    protected readonly CompositeDisposable Disposables = [];

    // --- Service commun au vues models

    /// <summary>
    /// Service statique permettant l'affichage de boîtes de dialogue et d'interactions utilisateur.
    /// </summary>
    protected static IDialogService? Dialog { get; set; }

    /// <summary>
    /// Accesseur vers le rapporteur de progression global pour les opérations asynchrones.
    /// </summary>
    internal static ProgressReporter Progress => ProgressReporter.Instance;

    /// <summary>
    /// Service de validation d'URL provenant du magasin de données.
    /// </summary>
    internal UrlValidator LinkValidator => Store.Validator;




    // --- Données commune de l'application

    /// <summary>
    /// Accès au service principal de gestion des données de l'application (Singleton).
    /// </summary>
    internal DatasStore Store => DatasStore.Instance;



    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="DatasViewModelBase"/>.
    /// </summary>
    public DatasViewModelBase() { }

}