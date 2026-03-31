using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using WebMarks.Services.Dialog.Models;


namespace WebMarks.Services.Dialog.Views;

public partial class MboxView : UserControl, IOverlayHost
{
    public MboxView()
    {
        InitializeComponent();
        IsVisible = false; // Caché par défaut
        Opacity = 0;
    }

    public async Task<DialogResult> ShowOverlayAsync(object viewModel)
    {
        if (viewModel is not MboxViewModel vm) return DialogResult.None;

        // On cherche le conteneur parent (la Grid de MainWindow)
        var parentGrid = Parent as Panel;

        // On récupère tous les frères de l'overlay (le contenu de l'appli)
        var otherChildren = parentGrid?.Children.Where(c => c != this).ToList();

        var tcs = new TaskCompletionSource<DialogResult>();
        DataContext = vm;

        // --- BLOQUER UNIQUEMENT LES FRÈRES ---
        if (otherChildren != null)
            foreach (var child in otherChildren) child.IsHitTestVisible = false;

        IsVisible = true;
        vm.IsActive = true;
        Opacity = 1;

        vm.RequestClose += async (result) =>
        {
            Opacity = 0;
            await Task.Delay(200);

            // --- RÉACTIVER ---
            if (otherChildren != null)
                foreach (var child in otherChildren) child.IsHitTestVisible = true;

            vm.IsActive = false;
            IsVisible = false;
            DataContext = null;
            tcs.SetResult(result);
        };

        return await tcs.Task;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // On récupère la fenêtre qui contient ce contrôle
        var topLevel = TopLevel.GetTopLevel(this);

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // On n'enregistre comme hôte global QUE si c'est la fenêtre principale
            if (topLevel == desktop.MainWindow)
            {
                DialogService.OverlayHost = this;
            }
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        // Nettoyage si la vue qui part est l'hôte actuel
        if (DialogService.OverlayHost == this)
        {
            DialogService.OverlayHost = null;
        }
    }

    /*

    // Auto-enregistrement au chargement
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        DialogService.OverlayHost = this;
    }*/
}