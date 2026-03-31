using System;
using System.Collections.Generic;
using Avalonia.Platform.Storage;

namespace WebMarks.Services.Dialog.Models;


public abstract record DialogOption
{
    public virtual string Title { get; init; } = "Titre";
    public string[]? Patterns { get; init; } = null;
    public bool IncludeAllFilesFilter { get; init; } = true;


    public IReadOnlyList<FilePickerFileType> GetFileType()
        => GetFileTypeFilters(Patterns, IncludeAllFilesFilter);


    public static IReadOnlyList<FilePickerFileType> GetFileTypeFilters(string[]? patterns, bool includeAllFile = false)
    {
        if (patterns is null || patterns.Length == 0) return [FilePickerFileTypes.All];

        List<FilePickerFileType> list = [FilePickerFileTypes.All];

        foreach (string p in patterns)
        {
            string[] parts = p.Split('|');

            // On sépare par ';' pour supporter : "*.sqlite;*.db"
            string[] extensions = parts[0].Split(';', StringSplitOptions.RemoveEmptyEntries);
            string description = parts.Length > 1 ? parts[1] : extensions[0];

            list.Add(new FilePickerFileType(description)
            {
                Patterns = extensions
            });
        }

        if (includeAllFile || list.Count == 0)
            list.Add(new FilePickerFileType("Tous les fichiers")
            {
                Patterns = ["*"]
            });

        return list;
    }

}


public record OpenDialogOption : DialogOption
{
    public new string Title { get; init; } = "Ouvrir fichier";
    public bool MultiSelect { get; init; } = false;
}



public record SaveDialogOption : DialogOption
{
    public bool Save { get; init; } = false;
    public string? DefaultFileName { get; init; }
}
