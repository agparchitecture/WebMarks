using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using WebMarks.Services.Dialog.Models;

namespace WebMarks.Services.Dialog.Views;

public partial class MboxWindow : Window
{



    public MboxWindow()
    {
        InitializeComponent();

        // Création d'un bitmap transparent vide de 16/16
        Icon = new WindowIcon(new WriteableBitmap(new PixelSize(16, 16), new Vector(16, 16), PixelFormat.Rgba8888, AlphaFormat.Premul));
    }

    public async Task<DialogResult> ShowDialogCustom(Window owner, MboxViewModel vm)
    {
        // On définit le DataContext de la fenêtre entière
        DataContext = vm;

        // ShowDialog bloque l'interaction avec 'owner' jusqu'à la fermeture
        // On ne 'await' pas ShowDialog ici car on veut attendre le résultat de la vue
        Task<DialogResult> task = MboxViewControl.ShowOverlayAsync(vm);

        await ShowDialog(owner);

        return await task;
    }

}