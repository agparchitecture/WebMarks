# WebMarks

[Changelog](CHANGELOG.md) | [License](LICENSE.md)

**WebMarks** est un gestionnaire et vérificateur de marque-pages (bookmarks) pour navigateurs web. L'objectif est de centraliser, nettoyer et vérifier la validité de vos liens favoris pour éviter les "liens morts" (erreurs 404, domaines expirés, etc.).

**Aperçus**
![Aperçus principal de l'application](MdAssets/screenshot-main.png)

---

## État du projet (Alpha)

**Version actuelle :** [v0.1.0](CHANGELOG.md)

Le projet est actuellement en phase de développement initial (**Alpha**).  
Développé en **C#** avec le framework **Avalonia UI** et **ReactiveUI**, il s'agit d'un projet passion mené en autodidacte.

### Fonctionnalités actuelles

* **Lecture de base de données :** Support initial pour **Mozilla Firefox** (lecture du fichier `places.sqlite`).
* **Vérification des liens :** Analyse de la validité des URLs stockées.
* **Interface Réactive :** Utilisation de ReactiveUI pour une navigation fluide.

---

## Stack Technique

* **Langage :** C# (.NET 8.0+)
* **Interface :** [Avalonia UI](https://avaloniaui.net) (Multiplateforme)
* **Pattern :** MVVM avec [ReactiveUI](https://www.reactiveui.net)
* **Base de données :** SQLite (via `Microsoft.Data.Sqlite`)

---

## Installation & Utilisation (Développement)

1. **Prérequis :**

   * SDK .NET 9.0 ou supérieur.
   * Un navigateur Firefox installé (pour les tests de lecture).

<!-- 2. **Clonage :**

   ```bash
   git clone https://github.com
   cd WebMarks 
   ```
-->
