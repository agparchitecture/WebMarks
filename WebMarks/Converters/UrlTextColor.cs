using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using WebMarks.Models;


namespace WebMarks.Converters;


/// <summary>
/// Convertisseur gérant la couleur du texte des URL en fonction de leur métadonnées 
/// et du thème actuel (Clair/Sombre) d'Avalonia.
/// Si la référence n'est pas trouvée renvois une couleur jaune.
/// </summary>
/// <remarks> imposé comme resource au niveau du app.axaml </remarks>
public class UrlTextColor : IValueConverter, IDisposable
{
    // EVO
    // correction : pas de mise à jour après changement de theme
    // Pas d'appel à dispose car appale comme element static => fuite mémoire avec l'evenement.
    // Au lieu d'utiliser un convertisseur pour la couleur par défaut, utilisez les Styles dans votre XAML. 
    // Laissez votre convertisseur retourner null pour le cas par défaut :

    private IBrush _defaultTextForegroundCache;

    /// <summary>
    /// Initialise une nouvelle instance du convertisseur et s'abonne aux changements de thème.
    /// </summary>
    public UrlTextColor()
    {
        _defaultTextForegroundCache = GetDefaultColor();

        if (Application.Current != null)
            Application.Current.ActualThemeVariantChanged += OnThemeChanged;
    }

    /// <summary>
    /// Récupère la brosse de texte standard (noir/blanc) selon le thème actif.
    /// </summary>
    /// <returns>La brosse système ou une brosse de secours (jaune) en cas d'échec.</returns>
    private IBrush GetDefaultColor()
    {
        var currentTheme = Application.Current?.ActualThemeVariant;

        // Tente de récupérer la ressource standard "TextControlForeground" adaptée au thème
        if (Application.Current != null &&
            Application.Current.TryGetResource("TextControlForeground", currentTheme, out var res) &&
            res is IBrush brush)
        {
            return brush;
        }

        return Brushes.Yellow; // Couleur de secours bien visible si la ressource est introuvable
    }

    /// <summary>
    /// Met à jour le cache de la couleur par défaut lors d'un changement de thème Windows/App.
    /// </summary>
    private void OnThemeChanged(object? sender, EventArgs e)
    {
        _defaultTextForegroundCache = GetDefaultColor();
    }

    /// <summary>
    /// Logique de conversion : Définit la couleur du texte selon les propriétés de l'URL.
    /// </summary>
    /// <param name="value">L'objet UrlBase à évaluer.</param>
    /// <returns>Une brosse (IBrush) correspondant à l'état de l'URL ou la couleur par défaut du thème.</returns>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not UrlBase item)
            return Brushes.Yellow;  //_defaultTextForegroundCache;

        // 2. Analyse des métadonnées de l'URL
        UrlMetadata? meta = UrlMetadata.FromUrl(item.Url);
        if (meta is null)
            return Brushes.Red;

        // 3. Sécurité (DarkNet ou IP directe)
        if (meta.HostInfo.IsDarkNet || meta.HostInfo.IsIP)
            return Brushes.Red;

        // 4. Liens vers des fichiers locaux
        if (meta.IsLocalFileLink)
            return Brushes.Blue;

        // 1. Cas spécifique (Orange)
        if (item.IsSpecific)
            return Brushes.Orange;

        // 5. Retourne la couleur standard (Noir ou Blanc selon le thème)
        return _defaultTextForegroundCache;
    }

    /// <summary>
    /// Non supporté pour ce convertisseur (Binding OneWay uniquement).
    /// </summary>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();


    /// <summary>
    /// Libère l'abonnement à l'événement de changement de thème pour éviter les fuites de mémoire.
    /// </summary>
    public void Dispose()
    {
        if (Application.Current != null)
            Application.Current.ActualThemeVariantChanged -= OnThemeChanged;

        // Indique au Garbage Collector que l'objet a été nettoyé manuellement
        // et qu'il n'a pas besoin d'appeler le finaliseur (si présent dans une classe dérivée).
        GC.SuppressFinalize(this);
    }
}
