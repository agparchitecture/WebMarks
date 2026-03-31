using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace WebMarks.Converters;

/// <summary>
/// Convertit un entier en booléen selon une condition définie dans ConverterParameter.
/// </summary>
/// <remarks>
/// Exemples de paramètres :
/// >5   valeur > 5
/// >=3  valeur ≥ 3
/// <10  valeur < 10
/// <=2  valeur ≤ 2
/// ==0  valeur = 0
/// !=0  valeur ≠ 0
/// 5    équivalent à ==5
/// </remarks>
public class IntToIsVisible : IValueConverter
{

    /// <summary>
    /// Convertit une valeur entière en un booléen en effectuant une comparaison logique 
    /// basée sur un seuil et un opérateur fournis en paramètre.
    /// </summary>
    /// <param name="value">La valeur entière d'entrée à tester.</param>
    /// <param name="targetType">Le type de destination (attendu : <see cref="bool"/>).</param>
    /// <param name="parameter">
    /// Une chaîne de caractères définissant l'opération (ex: ">10", "<=5", "==0"). 
    /// Par défaut, effectue ">0" si le paramètre est vide ou invalide.
    /// </param>
    /// <param name="culture">La culture utilisée pour la conversion (non utilisée ici).</param>
    /// <returns>
    /// <c>true</c> si la condition de comparaison est remplie ; sinon <c>false</c>. 
    /// Retourne <c>false</c> si la valeur d'entrée n'est pas un entier.
    /// </returns>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not int v)
            return false;

        int threshold = 0;
        ReadOnlySpan<char> op = ">";

        if (parameter is string p && !string.IsNullOrWhiteSpace(p))
        {
            ReadOnlySpan<char> span = p.AsSpan().Trim();

            if (span.Length >= 2)
            {
                var first = span[0];
                var second = span[1];

                if ((first == '>' || first == '<' || first == '=' || first == '!') && second == '=')
                {
                    op = span[..2];
                    if (int.TryParse(span[2..], out threshold))
                        return Compare(v, threshold, op);

                    return false; // Échec du parsing du seuil
                }
            }

            if (span.Length >= 1)
            {
                var first = span[0];

                if (first == '>' || first == '<')
                {
                    op = span[..1];
                    if (int.TryParse(span[1..], out threshold))
                        return Compare(v, threshold, op);

                    return false; // Échec du parsing du seuil
                }
            }

            if (!int.TryParse(span, out threshold))
                return false;
        }

        return Compare(v, threshold, op);
    }


    /// <summary>
    /// Exécute la comparaison arithmétique entre la valeur d'entrée et le seuil.
    /// </summary>
    /// <param name="v">La valeur à comparer.</param>
    /// <param name="t">Le seuil de comparaison (threshold).</param>
    /// <param name="op">L'opérateur logique sous forme de span (>, >=, <, <=, ==, !=).</param>
    /// <returns>Le résultat booléen de l'expression logique.</returns>
    private static bool Compare(int v, int t, ReadOnlySpan<char> op) => op switch
    {
        ">" => v > t,
        ">=" => v >= t,
        "<" => v < t,
        "<=" => v <= t,
        "==" => v == t,
        "!=" => v != t,
        _ => v >= t
    };

    /// <summary>
    /// Conversion inverse non implémentée.
    /// </summary>
    /// <exception cref="NotImplementedException">Toujours levée.</exception>
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}