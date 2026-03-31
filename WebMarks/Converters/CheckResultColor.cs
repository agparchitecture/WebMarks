using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using WebMarks.Models;

namespace WebMarks.Converters;


/// <summary>
/// Convertisseur permettant de déterminer la couleur associée à un état de vérification d'URL.
/// Utilisé dans le binding de l'interface utilisateur pour afficher une couleur en fonction
/// de l'état et du résultat du contrôle.
/// </summary>
public class CheckColorConverter : IValueConverter
{
    /// <summary>
    /// Convertit la donnée provenant de la source (ViewModel) vers une valeur utilisable
    /// par la vue (UI), généralement une couleur de type <see cref="IImmutableSolidColorBrush"/>.
    /// </summary>
    /// <param name="value">Objet provenant du binding, attendu de type <see cref="UrlCheck"/>.</param>
    /// <param name="targetType">Type de la propriété cible du binding.</param>
    /// <param name="parameter">Paramètre optionnel du binding.</param>
    /// <param name="culture">Informations de culture utilisées pour la conversion.</param>
    /// <returns>
    /// Une couleur représentant l'état du contrôle de l'URL.
    /// Retourne <see cref="Brushes.Transparent"/> si la valeur est nulle ou invalide.
    /// </returns>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) //FIXME : placer couleur en fonction des options
    {
        if (value is null || value is not UrlCheck ch)
            return Brushes.Transparent;

        if (ch.IsChecked)
            return GetCheckColor(ch);

        return ch.State switch
        {
            CheckState.Unknown => Brushes.Transparent,
            CheckState.Waiting => Brushes.Gray,
            CheckState.Started => Brushes.Blue,
            CheckState.InProgress => Brushes.Blue,
            CheckState.Canceled => Brushes.LightBlue,
            CheckState.Finish => GetCheckColor(ch),
            _ => Brushes.Transparent // Cas par défaut (discard)
        };
    }

    /// <summary>
    /// Détermine la couleur finale du contrôle en fonction du résultat de la vérification.
    /// </summary>
    /// <param name="ch">Objet représentant le résultat du contrôle d'URL.</param>
    /// <returns>
    /// Une couleur indiquant l'état final :
    /// <list type="bullet">
    /// <item><description>Vert : URL valide sans redirection.</description></item>
    /// <item><description>Vert clair : URL valide avec redirection.</description></item>
    /// <item><description>Orange : URL invalide avec redirection.</description></item>
    /// <item><description>Rouge : erreur détectée.</description></item>
    /// <item><description>Jaune : état indéterminé.</description></item>
    /// </list>
    /// </returns>
    private IImmutableSolidColorBrush GetCheckColor(UrlCheck ch)
    {
        if (ch.IsValid)
            return !ch.IsRedirected ? Brushes.Green : Brushes.LightGreen;

        if (ch.IsRedirected) // KO + redirection
            return Brushes.Orange;

        if (ch.HasError)
            return Brushes.Red;

        return Brushes.Yellow;
    }


    /// <summary>
    /// Conversion inverse non implémentée.
    /// </summary>
    /// <exception cref="NotImplementedException">Toujours levée.</exception>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}