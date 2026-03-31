using System.Threading.Tasks;
using WebMarks.Services.Dialog.Models;

namespace WebMarks.Services.Dialog;


/// <summary>
/// Définit un hôte capable d'afficher des boîtes de dialogue personnalisées sous forme d'overlay.
/// </summary>
public interface IOverlayHost
{
    /// <summary>
    /// Affiche une boîte de dialogue en superposition au-dessus du contenu actuel.
    /// </summary>
    /// <param name="viewModel">Le modèle de vue (typiquement un <see cref="MboxViewModel"/>) contenant les données du dialogue.</param>
    /// <returns>Une tâche représentant l'opération asynchrone, contenant le <see cref="DialogResult"/> choisi par l'utilisateur.</returns>
    /// <exception cref="System.ArgumentException">Levée si le type de viewModel n'est pas supporté par l'hôte.</exception>
    Task<DialogResult> ShowOverlayAsync(object viewModel);
}