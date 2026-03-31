using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using WebMarks.Models;


namespace WebMarks.Converters;


/// <summary>
/// Convertisseur gérant la visibilité d'un control si l'oject principal n'est pas null
/// </summary>
public class NullToVisible : IValueConverter
{
    /// <summary>
    /// Logique de conversion : True si l'object est non null
    /// </summary>
    /// <param name="value">L'objet évaluer.</param>
    /// <returns>False si l'oject est null sinon True</returns>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is not null;

    /// <summary>
    /// Non supporté pour ce convertisseur (Binding OneWay uniquement).
    /// </summary>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

}
