# Architecture & Domain-Driven Design (DDD)

## 1. Architecture Hexagonale (Ports & Adaptateurs)
Le backend est strictement divisé en 4 couches concentriques. Les dépendances pointent toujours vers l'intérieur.
- **StockManagement.Domain :** Le cœur absolu. Ne contient QUE du code C# pur. AUCUNE dépendance à Entity Framework, ASP.NET, ou à la base de données.
- **StockManagement.Application :** Orchestre les cas d'usage. Contient les DTOs et les Interfaces (Ports) comme `IArticleRepository`. Dépend uniquement du Domain.
- **StockManagement.Infrastructure :** Implémente les accès aux données (Adaptateurs). Dépend de l'Application.
- **StockManagement.Api :** Point d'entrée HTTP. Injecte les dépendances. Dépend de l'Application et de l'Infrastructure.

## 2. Règles du Domain-Driven Design (DDD)
- **Pas de modèle anémique :** Les entités (`Article`, `FoodArticle`, `NonFoodArticle`) ne doivent PAS avoir de setters publics. Les modifications d'état passent par des méthodes métiers (ex: `AddProvisioning()`, `PerformInventory()`).
- **Objets de Valeur (Value Objects) :** Utiliser des `record` immuables pour les concepts métiers avec des règles de validation propres :
  - `Ean13` (doit contenir 13 chiffres)
  - `Money` (gestion des prix)
  - `VatRate` (Taux de TVA)
- **Gestion du Stock :** Le stock n'est pas une simple variable `int Quantity`. C'est un calcul dynamique basé sur une collection interne de mouvements de stock (`StockMovement`).