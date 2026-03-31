using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace WebMarks.Core;



/// <summary>
/// Une collection observable spécialisée permettant des modifications groupées (Bulk) 
/// et des opérations de tri/remplacement avec suspension des notifications UI.
/// </summary>
/// <typeparam name="T">Le type des éléments dans la collection.</typeparam>
public class SilentBulkObservableCollection<T> : ObservableCollection<T>
{
    private bool _suppressNotification = false;

    /// <summary>
    /// Suspend les notifications et retourne un objet à utiliser dans un bloc <c>using</c> 
    /// pour garantir la réactivation automatique via <see cref="ResumeNotifications"/>.
    /// </summary>
    /// <returns>Un <see cref="IDisposable"/> qui appelle <see cref="ResumeNotifications"/> à la fin du bloc.</returns>
    public IDisposable SuppressNotifications()
    {
        SuspendNotifications();
        return new NotificationSuspender(this);
    }

    /// <summary>
    /// Trie la collection en place selon une clé donnée sans déclencher de notifications intermédiaires.
    /// </summary>
    /// <typeparam name="TKey">Le type de la clé de tri.</typeparam>
    /// <param name="keySelector">La fonction de sélection de la clé de tri.</param>
    /// <param name="ascending">Indique si le tri doit être croissant (<c>true</c>) ou décroissant (<c>false</c>).</param>
    public void Sort<TKey>(Func<T, TKey> keySelector, bool ascending = true)
    {
        using (SuppressNotifications())
        {
            var sorted = ascending
                ? Items.OrderBy(keySelector).ToList()
                : Items.OrderByDescending(keySelector).ToList();

            Items.Clear();
            foreach (var item in sorted) Items.Add(item);
        }
    }

    /// <summary>
    /// Remplace un élément existant par un nouveau. Si les notifications sont suspendues, 
    /// le changement sera répercuté lors de l'appel à <see cref="ResumeNotifications"/>.
    /// </summary>
    /// <param name="oldItem">L'élément existant à remplacer.</param>
    /// <param name="newItem">Le nouvel élément à insérer à la même position.</param>
    public void Replace(T oldItem, T newItem)
    {
        int index = Items.IndexOf(oldItem);
        if (index >= 0)
        {
            Items[index] = newItem;
            if (!_suppressNotification)
            {
                OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, newItem, oldItem, index));
            }
        }
    }

    /// <summary>
    /// Ajoute une séquence d'éléments à la collection et ne déclenche qu'une seule notification globale à la fin.
    /// </summary>
    /// <param name="list">L'énumération des éléments à ajouter.</param>
    /// <param name="clear">Si <c>true</c>, vide la collection avant de procéder à l'ajout.</param>
    public void AddRange(IEnumerable<T> list, bool clear = false)
    {
        if (list == null) return;
        using (SuppressNotifications())
        {
            if (clear) Items.Clear();
            foreach (var item in list) Items.Add(item);
        }
    }

    /// <summary>
    /// Remplace l'intégralité du contenu de la collection par une nouvelle séquence d'éléments de manière atomique.
    /// </summary>
    /// <param name="newList">La nouvelle séquence d'éléments à définir.</param>
    public void SetContents(IEnumerable<T> newList)
    {
        using (SuppressNotifications())
        {
            Items.Clear();
            if (newList == null) return;
            foreach (var item in newList) Items.Add(item);
        }
    }

    /// <summary>
    /// Supprime une séquence d'éléments de la collection et ne déclenche qu'une seule notification globale à la fin.
    /// </summary>
    /// <param name="list">L'énumération des éléments à retirer.</param>
    public void RemoveRange(IEnumerable<T> list)
    {
        if (list == null) return;
        using (SuppressNotifications())
        {
            foreach (var item in list) Items.Remove(item);
        }
    }

    /// <summary>
    /// Active manuellement le mode silencieux pour ignorer les événements de modification de collection.
    /// </summary>
    public void SuspendNotifications() => _suppressNotification = true;

    /// <summary>
    /// Désactive le mode silencieux et force un rafraîchissement complet des contrôles liés à l'interface utilisateur.
    /// </summary>
    public void ResumeNotifications()
    {
        _suppressNotification = false;
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    /// <summary>
    /// Intercepte l'événement de modification pour vérifier si les notifications sont suspendues.
    /// </summary>
    /// <param name="e">Arguments de l'événement.</param>
    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        if (!_suppressNotification) 
            base.OnCollectionChanged(e);
    }

    /// <summary>
    /// Gère la libération automatique de la suspension des notifications via l'interface <see cref="IDisposable"/>.
    /// </summary>
    private sealed class NotificationSuspender : IDisposable
    {
        private readonly SilentBulkObservableCollection<T> _collection;

        /// <summary>
        /// Initialise une nouvelle instance de <see cref="NotificationSuspender"/>.
        /// </summary>
        /// <param name="collection">La collection parente à notifier lors du Dispose.</param>
        public NotificationSuspender(SilentBulkObservableCollection<T> collection) => _collection = collection;

        /// <summary>
        /// Appelle <see cref="ResumeNotifications"/> sur la collection parente.
        /// </summary>
        public void Dispose() => _collection.ResumeNotifications();
    }
}

/* Utilisation :
Voici quelques exemples concrets pour exploiter au mieux les capacités de ta nouvelle collection SilentBulkObservableCollection dans ton projet WebMarks.
1. Chargement initial (Mode atomique)
Idéal pour éviter que ton interface (DataGrid/ListBox) ne scintille pendant l'ajout de centaines de marque-pages.

// Remplace tout le contenu d'un coup
_loadedMarks.SetContents(newMarksFromDatabase);
// Ou ajoute à la suite sans notifier à chaque item
_loadedMarks.AddRange(newItems, clear: false);

2. Utilisation sécurisée avec le bloc using
C'est la méthode la plus robuste. Si une erreur survient pendant le traitement, le using garantit que les notifications seront réactivées quoi qu'il arrive.

using (_loadedMarks.SuppressNotifications())
{
    // On peut faire plusieurs opérations complexes
    _loadedMarks.Clear();
    
    foreach (var folder in selectedFolders)
    {
        var marks = GetMarks(folder);
        foreach (var m in marks) _loadedMarks.Add(m);
    }
    
    // Le ResumeNotifications() est appelé automatiquement ici à la sortie du bloc
}

3. Mise à jour d'un élément (Replace)
Pratique quand tu reçois le résultat d'un test de validité d'URL (Check) pour un marque-page précis sans vouloir recharger toute la liste.

public void UpdateCheckResult(Mark oldMark, Mark updatedMark)
{
    // Met à jour l'item à son index actuel et notifie l'UI
    _loadedMarks.Replace(oldMark, updatedMark);
}

4. Tri dynamique
Très utile si tu as des boutons "Trier par Nom" ou "Trier par URL" dans ton interface.

// Tri par nom alphabétique
_loadedMarks.Sort(m => m.Title, ascending: true);
// Tri par nom de domaine
_loadedMarks.Sort(m => m.Url, ascending: true);

5. Suppression de masse (Multi-sélection)
Si l'utilisateur sélectionne 50 éléments et appuie sur "Supprimer", tu ne veux pas 50 rafraîchissements d'interface.

var toRemove = SelectedMarks.ToList();
_loadedMarks.RemoveRange(toRemove);

------------------------------
Lequel de ces exemples souhaites-tu que nous intégrions en priorité dans ton service AppDatasServices ?

* L'intégration du tri automatique après le chargement des données.
* La gestion de la suppression multiple via RemoveRange.
* La mise à jour asynchrone des résultats avec Replace.
*/