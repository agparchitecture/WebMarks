using System;
using System.ComponentModel;
using System.Reflection;

namespace WebMarks.Core;

/// <summary>
/// Class des fonctions d'extensions des énumérations
/// </summary>
public static class EnumExtensions
{
    /// <summary>
    /// Récupère le texte de l'attribut [Description] d'une valeur d'énumération.
    /// </summary>
    public static string GetDescription_is(this Enum value)
    {
        FieldInfo? field = value.GetType().GetField(value.ToString());

        return field?.GetCustomAttribute<DescriptionAttribute>()?.Description
               ?? value.ToString();
    }

}