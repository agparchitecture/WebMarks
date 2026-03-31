# Changelog

Toutes les modifications notables de ce projet sont documentées dans ce fichier.

Le format est basé sur [Keep a Changelog](https://keepachangelog.com),
et ce projet respecte le [Le Versionnage Sémantique](https://semver.org).

## - 2025-05-22

### Ajouté

- Initialisation du projet **WebMarks** (Gestionnaire de marque-pages).
- Choix du framework **Avalonia UI** avec le pattern **ReactiveUI**.
- Support initial de la lecture de la base de données **Firefox** (`places.sqlite`).
- Système de vérification de la validité des URLs (liens morts, redirection, erreur, ...).
- Configuration du fichier `.gitignore` pour exclure récursivement les dossiers de build (`obj/`, `bin/`, `Debug/`, `Release/`, etc.).
- Ajout de la licence **MIT** avec mention de copyright.
- Création du **README.md** principal.

### Technique

- Développement en **C#** (Target .NET 9.0+).
- Structure de dossiers organisée (`Src/`, `obj/`, `bin/`).
- Gestion multi-architecture (x64, x86, ARM, ARM64) dans les règles d'exclusion.
