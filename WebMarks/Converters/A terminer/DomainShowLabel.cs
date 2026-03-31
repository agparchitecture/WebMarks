using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using WebMarks.Models;

namespace WebMarks.Converters;

public class DomainShowLabel : IMultiValueConverter
{

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        // values[0] = Votre objet Domain
        // values[1] = Votre enum DomainLabel (venant du binding)

        if (values.Count < 2 || values[0] is not Domain d || values[1] is not DomainLabel dl)
            return "Erreur conversion";

        if (d.IsSpecific) return d.Url;

        UrlMetadata? meta = UrlMetadata.FromUrl(d.Url);
        if (meta is null) return d.Url;

        return dl switch
        {
            DomainLabel.Autorithy => meta.HostInfo.Authority,
            DomainLabel.Host => meta.HostInfo.Authority,
            DomainLabel.Url => d.Url,
            _ => d.Url
        };
    }

    // Convertit la donnée de la vue vers la source (utile pour le Binding TwoWay)
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

}
