using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace WebMarks.Converters;

/// <summary>
/// Convertit une valeur booléenne en couleur (<see cref="IBrush"/>).
/// </summary>
/// <remarks>
/// Le convertisseur accepte un paramètre optionnel permettant de définir les couleurs utilisées.
/// Le format du paramètre est une chaîne contenant jusqu'à trois couleurs séparées par des virgules :
/// <c>erreur,ok,inconnu</c>.
/// <para>
/// Exemples :
/// <list type="bullet">
/// <item><description><c>"Red,Green,Yellow"</c> : définit les trois couleurs.</description></item>
/// <item><description><c>",Blue"</c> : change seulement la couleur pour la valeur <c>true</c>.</description></item>
/// <item><description><c>",,Yellow"</c> : change seulement la couleur pour la valeur <c>null</c> ou inconnue.</description></item>
/// </list>
/// </para>
/// Si une couleur est absente ou invalide, la valeur par défaut est utilisée.
/// </remarks>
public class BoolToColor : IValueConverter
{
    /// <summary>
    /// Couleur utilisée lorsque la valeur est <c>false</c>.
    /// </summary>
    private static readonly IBrush defaultError = Brushes.Red;

    /// <summary>
    /// Couleur utilisée lorsque la valeur est <c>true</c>.
    /// </summary>
    private static readonly IBrush defaultOk = Brushes.Green;

    /// <summary>
    /// Couleur utilisée lorsque la valeur est <c>null</c> ou inconnue.
    /// </summary>
    private static readonly IBrush defaultUnknown = Brushes.Orange;

    /// <summary>
    /// Convertit une valeur booléenne en couleur.
    /// </summary>
    /// <param name="value">Valeur à convertir (attendue : <see cref="bool"/>).</param>
    /// <param name="targetType">Type cible de la liaison.</param>
    /// <param name="parameter">
    /// Paramètre optionnel permettant de définir les couleurs sous la forme
    /// <c>erreur,ok,inconnu</c>.
    /// </param>
    /// <param name="culture">Culture utilisée pour la conversion.</param>
    /// <returns>
    /// Une instance de <see cref="IBrush"/> correspondant à l'état de la valeur.
    /// </returns>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        IBrush error = defaultError;
        IBrush ok = defaultOk;
        IBrush unknown = defaultUnknown;

        if (parameter is string colorParam)
        {
            var colors = colorParam.Split(',');

            if (colors.Length > 0 && !string.IsNullOrWhiteSpace(colors[0]))
                error = ParseColor(colors[0], error);

            if (colors.Length > 1 && !string.IsNullOrWhiteSpace(colors[1]))
                ok = ParseColor(colors[1], ok);

            if (colors.Length > 2 && !string.IsNullOrWhiteSpace(colors[2]))
                unknown = ParseColor(colors[2], unknown);
        }

        if (value is bool b)
            return b ? ok : error;

        return unknown;
    }

    /// <summary>
    /// Convertit une chaîne représentant une couleur en <see cref="IBrush"/>.
    /// </summary>
    /// <param name="name">Nom ou valeur hexadécimale de la couleur.</param>
    /// <param name="fallback">Couleur utilisée si la conversion échoue.</param>
    /// <returns>Une instance de <see cref="IBrush"/>.</returns>
    private static IBrush ParseColor(string name, IBrush fallback)
    {
        if (Color.TryParse(name, out var c))
            return new SolidColorBrush(c);

        return fallback;
    }

    /// <summary>
    /// Conversion inverse non implémentée.
    /// </summary>
    /// <exception cref="NotImplementedException">Toujours levée.</exception>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}