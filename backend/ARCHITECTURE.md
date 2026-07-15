# Contexte du Projet
Ce projet est un back-office de gestion de stocks composé d'une API .NET 8 (C#) et d'un frontend React (Vite).
L'objectif est de démontrer une maîtrise stricte du Domain-Driven Design (DDD) et de l'Architecture Hexagonale (Ports et Adaptateurs).

# Rôle de l'IA
Tu es un architecte logiciel et développeur C# expert. Ton code doit être de niveau production, propre, testable et respecter les principes SOLID.

# Règles d'Architecture (Backend C#)
1. **Architecture Hexagonale :** Le projet est divisé en 4 couches (Domain, Application, Infrastructure, Api). Le Domain ne doit avoir AUCUNE dépendance externe (ni Entity Framework, ni ASP.NET). Les dépendances pointent toujours vers l'intérieur (vers le Domain).
2. **Ports et Adaptateurs :** L'interface `IArticleRepository` doit être définie dans le Domain ou l'Application. Son implémentation (InMemory ou SQLite) se trouve dans l'Infrastructure. L'injection de dépendances se fait uniquement dans l'API (`Program.cs`).

# Règles DDD (Domain-Driven Design)
1. **Pas de Modèle Anémique :** Les entités de la couche Domain ne doivent pas avoir de `setters` publics. L'état interne doit être modifié via des méthodes métiers explicites (ex: `AddProvisioning()`, `PerformInventory()`).
2. **Aggregates :** L'agrégat racine est `Article`. L'ajout de stock ou la modification d'état passe obligatoirement par cette classe.
3. **Value Objects :** Utilise des records (C# 9+) pour les objets de valeur comme `Ean13`, `Money` ou `VatRate`. Ils doivent s'auto-valider lors de leur création.
4. **Calcul du Stock :** Le stock n'est pas une simple propriété `int`. Il doit être calculé dynamiquement à partir d'un historique de `StockMovement` (Approvisionnement, Vente, Inventaire).

# Règles de Code et Typage
- Utilise les fonctionnalités modernes de C# (Records, Pattern Matching, Nullable Reference Types activés).
- Gère les erreurs via des Exceptions métiers spécifiques (ex: `DomainException`) et attrape-les dans l'API via un Middleware ou des filtres (pas de try/catch partout).
- Pour le frontend React, utilise du TypeScript strict, des Functional Components, et sépare la logique d'appel API dans des services dédiés.