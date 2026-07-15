# StockManagement

Application de gestion de stock composée d'une API ASP.NET Core 8, d'une
persistance SQLite et d'une interface React/Vite.

Le projet applique une architecture hexagonale et une modélisation orientée
domaine afin que les règles de stock restent indépendantes de l'API, de la base
de données et du frontend.

## Architecture

Le backend est organisé en quatre couches :

- `Domain` contient les agrégats, entités, Value Objects et règles métier. Il ne
  dépend d'aucun framework ni package externe.
- `Application` orchestre les cas d'usage, expose le port entrant
  `IArticleService`, définit les ports de persistance et transforme le modèle en
  DTOs. Elle dépend uniquement du Domain.
- `Infrastructure` implémente les adaptateurs de persistance avec Entity
  Framework Core et SQLite.
- `Backend` est l'adaptateur HTTP et le composition root. Il configure
  l'injection de dépendances, les contrôleurs, le middleware, Swagger et la base.

Le frontend React consomme uniquement les contrats HTTP. Il ne décide pas si un
article est vendable ou s'il exige une DLC : ces capacités sont calculées dans
le Domain puis exposées par les DTOs (`canBeSold`, `maximumSaleQuantity` et
`requiresExpirationDate`). L'état de péremption d'un lot est également fourni
par l'API avec `isExpired`.

## Choix et hypothèses

### Domain-Driven Design

`Article` est la racine de l'agrégat. `FoodArticle` et `NonFoodArticle`
encapsulent leurs comportements propres et protègent leurs invariants. Les
collections internes ne sont pas directement modifiables et les mutations
passent par des méthodes métier.

Les concepts qui portent leurs propres invariants sont modélisés par des Value
Objects, notamment `Ean13`, `Money`, `VatRate` et `ExpirationDate`.
`ArticleFactory` centralise les combinaisons autorisées lors de la création d'un
article. L'Application se limite à construire les Value Objects, appeler le
Domain et persister le résultat.

### Historique et calcul du stock

Le stock global n'est pas maintenu par un compteur mutable indépendant. Il est
reconstruit depuis l'historique des mouvements :

- un approvisionnement augmente le stock ;
- une vente le diminue ;
- un inventaire constitue un nouvel état de référence avec la quantité physique
  comptée.

Pour un article alimentaire, l'inventaire exige le détail complet des lots via
`BatchInventoryCount`. Chaque lot est réconcilié avec le comptage physique, puis
un mouvement global d'ajustement est enregistré avec la somme des quantités
comptées. La vue par lots et l'historique global restent ainsi synchronisés.

### Lots, péremption et FEFO

Chaque `FoodBatch` possède une `ExpirationDate`. Ce Value Object refuse une date
non initialisée ainsi qu'une date passée de plus de dix ans et expose
`IsExpired(currentDate)`.

Une vente alimentaire ignore les lots périmés et consomme les lots vendables par
date de péremption croissante. Ce choix applique FEFO (*First Expired, First
Out*) afin d'écouler en priorité le lot qui expirera le plus tôt. Le stock
vendable est donc distinct du stock physique total.

### EAN-13

L'EAN-13 est saisi par l'utilisateur et n'est pas généré par l'application. Le
Domain vérifie qu'il contient exactement treize chiffres et garantit son unicité
fonctionnelle par le cas d'usage de création.

### TVA

Le calcul du prix TTC reste dans le Domain. Le taux applicable dépend des
caractéristiques métier de l'article et n'est recalculé ni dans les contrôleurs
ni dans React.

## Prérequis

- Pour une exécution conteneurisée : Docker Desktop avec Docker Compose.
- Pour une exécution locale : SDK .NET 8, Node.js 20 et npm.

SQLite ne nécessite pas de service externe : la base est initialisée
automatiquement au démarrage de l'API.

## Lancer le projet avec Docker

La configuration Docker utilise des builds multi-stage :

- `backend/Dockerfile` compile l'API avec le SDK .NET 8, puis l'exécute avec
  l'image légère `aspnet:8.0-alpine` et un utilisateur non-root ;
- `frontend/Dockerfile` compile l'application avec Node.js 20 Alpine, puis sert
  les fichiers statiques avec Nginx Alpine ;
- `frontend/nginx.conf` renvoie les routes inconnues vers `index.html` afin que
  le routing de la SPA fonctionne après un rafraîchissement ;
- `docker-compose.yml` orchestre l'API, le frontend et le volume SQLite.

Depuis la racine du dépôt, construire les images et démarrer les services en
arrière-plan :

```powershell
docker compose up --build
```

Les services sont alors accessibles aux adresses suivantes :

| Service | Adresse depuis la machine | Port dans le conteneur |
| --- | --- | --- |
| Frontend | `http://localhost:8080` | `80` |
| API | `http://localhost:5000/api` | `8080` |

Le frontend reçoit `VITE_API_BASE_URL=http://localhost:5000/api` comme argument
de build. Les variables `VITE_*` sont intégrées au bundle statique par Vite :
après une modification de cette URL dans `docker-compose.yml`, il faut
reconstruire l'image frontend.

L'origine `http://localhost:8080` est autorisée par la configuration CORS de
l'API. La base SQLite est enregistrée dans le volume Docker `api-data`, ce qui
conserve les données lors d'un arrêt ou d'une recréation des conteneurs.

## Lancer le projet sans Docker

Depuis la racine du dépôt, restaurer puis lancer le backend :

```powershell
dotnet restore .\test-france-billet.sln
dotnet run --project .\backend\Backend.csproj --launch-profile http
```

L'API écoute sur `http://localhost:5258`. En environnement Development, Swagger
est disponible sur `http://localhost:5258/swagger`.

Dans un second terminal, toujours depuis la racine du dépôt, installer les
dépendances verrouillées puis lancer le frontend :

```powershell
Set-Location .\frontend
npm ci
npm run dev
```

Vite expose l'interface sur `http://localhost:5173`. Par défaut, elle appelle
`http://localhost:5258/api`. Une autre URL peut être fournie avec la variable
`VITE_API_BASE_URL`.

## Vérifications

Des tests unitaires sur le backend ont été intégrés pour garantir la qualité des features proposées.

Les tests unitaires backend sont regroupés dans deux projets xUnit :

- `StockManagement.Domain.Tests` couvre les invariants du Domain sans mocks,
  notamment `Ean13` et l'algorithme FEFO de `FoodArticle`.
- `StockManagement.Application.Tests` couvre l'orchestration applicative avec
  mocks `NSubstitute`, notamment l'appel au repository lors de la création d'un
  article.

Depuis la racine du dépôt, lancer toute la suite de tests :

```powershell
dotnet test .\test-france-billet.sln
```

Pour cibler un projet de tests précis :

```powershell
dotnet test .\backend\tests\StockManagement.Domain.Tests\StockManagement.Domain.Tests.csproj
dotnet test .\backend\tests\StockManagement.Application.Tests\StockManagement.Application.Tests.csproj
```

Les autres commandes utilisées pour valider la solution sont :

```powershell
dotnet build .\test-france-billet.sln --configuration Release
Set-Location .\frontend
npm run lint
npm run build
```

## Intelligence artificielle utilisée

Gemini 3.1 a été utilisé pour la rédaction des prompts passés à Codex.

Un dossier .agents a été mis en place afin de fournir les règles globales de l'application à l'IA.

Le développement et les audits ont été assistés par **OpenAI Codex basé sur
GPT-5.6 Sol, l'IA a été utilisée pour analyser l'ensemble du backend C# et du
frontend React, identifier les violations DDD/hexagonales, proposer et générer
les correctifs, puis vérifier les dépendances et les builds.

La génération de code a été pilotée par une démarche d'architecture stricte via
des agents : invariants d'abord dans le Domain, orchestration dans l'Application,
adaptateurs dans l'Infrastructure et DTOs de capacités pour garder React sans
règle métier.

La génération de code a été orchestrée de la façon suivante :

 - Exposition du besoin à Gemini.
 - Rédaction des prompts pour GPT par Gemini. Divisé par features/modifications principales.
 - Exécution des prompts par GPT 5.6 Sol.
 - Audit global sur le respect des règles de base avant chaque commit.

### Prompts utilisés

<details>
<summary>PROMPT de génération des prompts en se basant sur le sujet du test</summary>
Générer des prompts pour découper le développement du projet point par point, chaque prompt doit être clair et concis, optimisé pour la compréhension par l'IA GPT 5.6.
</details>

<details>
<summary>PROMPT 1 : DOMAIN LAYER - VALUE OBJECTS & ENUMS</summary>

Génère le code C# pour la couche Domain du projet de gestion de stock.
Focus uniquement sur les Value Objects et les Enums. Ne crée pas encore les Entités.

Spécifications :
- Crée un Value Object `Ean13` qui valide strictement que la valeur contient 13 chiffres.
- Crée un Value Object `VatRate` pour gérer les taux (5.5%, 10%, 20%).
- Crée les Enums : `ConsumptionType` (Takeaway, DineIn) et `PackagingLevel` (New, Refurbished, Unsalable).
- Crée un Enum `MovementType` (Provisioning, Sale, InventoryAdjustment).

Contraintes :
Utilise les `record` de C# pour les Value Objects. Aucune dépendance externe n'est autorisée.

</details>

<details>
<summary>PROMPT 2 : DOMAIN LAYER - AGGREGATE ROOT & ENTITIES</summary>

En utilisant les Value Objects précédemment créés, génère l'Agrégat racine `Article` et ses classes dérivées dans la couche Domain.

Spécifications :
- Crée une classe abstraite `Article` avec : Ean13, Name, PriceHt.
- Implémente une collection interne (encapsulée, IReadOnlyCollection) de `StockMovement`.
- Ajoute les méthodes métiers dans `Article` : `AddProvisioning(int quantity)`, `RecordSale(int quantity)`, et `PerformInventory(int countedQuantity)`. Ces méthodes génèrent des mouvements de stock.
- Ajoute une méthode `CalculateCurrentStock()` qui somme les approvisionnements et soustrait les ventes depuis le dernier inventaire.
- Crée `FoodArticle` (hérite de Article) avec `ExpirationDate` et `ConsumptionType`. Implémente le calcul du prix TTC (TVA 5.5% si Takeaway, sinon 10%).
- Crée `NonFoodArticle` (hérite de Article) avec `PackagingLevel`. Implémente le calcul du prix TTC (TVA 20%).

Contraintes :
Pas de setters publics (Modèle DDD riche). Lance des `DomainException` en cas de règles non respectées (ex: stock négatif).

</details>

<details>
<summary>PROMPT 3 : APPLICATION LAYER - USE CASES & PORTS</summary>

Génère le code pour la couche Application. Cette couche orchestre la logique métier sans connaître l'implémentation de la base de données.

Spécifications :
- Définis l'interface (Port) `IArticleRepository` avec les méthodes : `GetByEanAsync(Ean13 ean)`, `GetAllAsync()`, et `SaveAsync(Article article)`.
- Crée les DTOs nécessaires : `ArticleResponseDto`, `ProvisionStockDto`, `InventoryDto`.
- Crée un service `ArticleService` (ou des Use Cases isolés) qui implémente :
  1. L'ajout d'un nouvel article (alimentaire ou non).
  2. L'approvisionnement d'un article existant.
  3. La réalisation de l'inventaire d'un article.

Contraintes :
Cette couche ne doit référencer que le Domain. Gère la conversion des Entités vers les DTOs avant de renvoyer les données.

</details>

<details>
<summary>PROMPT 4 : INFRASTRUCTURE LAYER - REPOSITORY ADAPTER</summary>

Génère le code pour la couche Infrastructure. Implémente l'adaptateur pour la base de données.

Spécifications :
- Crée `InMemoryArticleRepository` qui implémente l'interface `IArticleRepository` définie dans la couche Application.
- Utilise un dictionnaire concurrent ou une liste statique en mémoire pour simuler la base de données de manière thread-safe.

(Alternative si tu veux utiliser SQLite : "Crée `StockManagementDbContext` avec EF Core (SQLite) et implémente `ArticleRepository` en gérant la conversion Ean13 et l'héritage d'Article (TPH - Table Per Hierarchy).")

</details>

<details>
<summary>PROMPT 5 : API LAYER - CONTROLLERS & SETUP</summary>

Génère le code pour la couche API Web (le point d'entrée de l'application).

Spécifications :
- Crée un `ArticlesController` (ou des Minimal APIs) exposant les routes REST pour :
  - GET /api/articles (Lister)
  - POST /api/articles (Créer)
  - POST /api/articles/{ean}/provision (Approvisionner)
  - POST /api/articles/{ean}/inventory (Inventaire)
- Dans `Program.cs`, configure l'injection de dépendances (associe `IArticleRepository` à son implémentation).
- Configure une politique CORS permissive pour autoriser le frontend React (localhost:5173).
- Ajoute un Middleware de gestion d'exceptions pour intercepter les `DomainException` et renvoyer un code HTTP 400 (Bad Request) propre au client.

</details>

<details>
<summary>PROMPT 6 : FRONTEND - TYPES & API SERVICES</summary>

Passe maintenant au développement du Frontend en React (TypeScript, Vite). Ne génère pas d'UI pour l'instant.

Spécifications :
- Génère les interfaces TypeScript (`Article`, `FoodArticle`, `NonFoodArticle`, `StockMovement`) correspondant exactement aux DTOs renvoyés par l'API C#.
- Crée un fichier `apiClient.ts` utilisant `fetch` ou `axios` configuré avec l'URL de base de l'API.
- Crée un fichier `articleService.ts` contenant les fonctions pour appeler les endpoints : `getArticles`, `createArticle`, `provisionStock`, `submitInventory`.

</details>

<details>
<summary>PROMPT 7 : FRONTEND - UI COMPONENTS</summary>

Génère les composants React pour l'interface utilisateur. Reste sur une UI fonctionnelle et minimaliste (pas besoin de bibliothèques CSS complexes, utilise du style natif ou Tailwind si tu préfères).

Spécifications :
- Crée un composant `ArticleList.tsx` qui récupère et affiche les articles dans un tableau. Affiche clairement l'EAN, le nom, le prix TTC, et le stock actuel (calculé par le backend).
- Ajoute des boutons d'action sur chaque ligne : "Approvisionner" et "Faire l'inventaire".
- Crée un composant `StockModal.tsx` qui s'ouvre au clic de ces boutons, permettant de saisir une quantité et d'appeler l'API correspondante.
- Gère le rafraîchissement automatique de la liste après une action réussie.


</details>

<details>
<summary>PROMPT 8 : FONCTIONNALITÉS MANQUANTES ET RÈGLES MÉTIERS AVANCÉES</summary>

L'objectif de cette étape est de terminer le projet en implémentant les fonctionnalités manquantes, de bout en bout (Domain, Application, Api, et Frontend).

Spécifications Backend (C#) :
1. Stock Vendable (Domain) : Ajoute une méthode `CalculateSellableStock()` dans l'entité `Article`.
   - Pour `FoodArticle`, le stock vendable est de 0 si la DLC (ExpirationDate) est dépassée par rapport à DateTime.UtcNow.
   - Pour `NonFoodArticle`, le stock vendable est de 0 si le PackagingLevel est 'Unsalable'.
   - Expose cette donnée dans `ArticleResponseDto`.
2. CRUD & Recherche (Application & API) :
   - Ajoute les Use Cases et Endpoints pour `UpdateArticle` et `DeleteArticle`.
   - Ajoute un endpoint `GET /api/articles/search` acceptant des query parameters optionnels (Name, Ean, ArticleType) pour la recherche multi-critères.
3. Actions en masse (Application & API) :
   - Crée les endpoints `POST /api/articles/bulk-provision` et `bulk-inventory` acceptant un `List<BulkOperationDto>` (contenant l'EAN et la quantité). Itère sur l'agrégat pour appliquer les changements.
4. Historique (Application & API) :
   - Crée un endpoint `GET /api/articles/{ean}/history` qui retourne l'IReadOnlyCollection de `StockMovement` d'un article.

Spécifications Frontend (React/TypeScript) :
1. UI Recherche & Liste : Ajoute une barre de recherche multi-critères au-dessus de la liste. Affiche la nouvelle colonne "Stock Vendable".
2. UI CRUD : Ajoute des boutons "Modifier" et "Supprimer" sur chaque ligne de la liste des articles.
3. UI Historique : Ajoute un bouton "Voir l'historique" qui ouvre une modale affichant un tableau chronologique des mouvements de stock (Date, Type d'opération, Quantité).

Contraintes strictes :
Continue de respecter le Domain-Driven Design. L'API ne doit pas contenir de logique métier : tout le calcul du stock vendable doit se faire au sein de l'Agrégat `Article` ou de ses classes dérivées. Mets à jour `IArticleRepository` si nécessaire.

</details>

<details>
<summary>PROMPT 9 : GESTION DES LOTS (BATCHES) ET ALGORITHME FEFO</summary>

L'objectif est d'améliorer la gestion des articles alimentaires en remplaçant la date de péremption globale par une gestion par "Lots" (Batches), et d'implémenter l'algorithme FEFO (First Expired, First Out) pour les ventes.

Spécifications Backend - Couche Domain :
1. Crée l'entité interne `FoodBatch` avec les propriétés `Id` (Guid), `RemainingQuantity` (int) et `ExpirationDate` (DateTime). Ajoute une méthode `Consume(int quantity)` qui décrémente la quantité, et `IsExpired(DateTime currentDate)`.
2. Modifie l'Agrégat `FoodArticle` :
   - Supprime la propriété globale `ExpirationDate`.
   - Remplace l'historique simple par une `IReadOnlyCollection<FoodBatch>`.
   - Modifie `AddProvisioning(int quantity, DateTime expirationDate)` pour instancier et ajouter un nouveau `FoodBatch`.
   - Implémente `RecordSale(int quantity)` avec la logique FEFO : trouve les lots non vides et non périmés, trie-les par `ExpirationDate` croissante, et consomme-les dans cet ordre jusqu'à satisfaire la quantité demandée. Lance une `DomainException` si le stock vendable est insuffisant.
   - Modifie `CalculateSellableStock()` pour sommer la quantité des lots non périmés.

Spécifications Backend - Couche Application & API :
1. Modifie `ProvisionStockDto` (ou `BulkOperationDto` si tu as fait la saisie en masse) pour inclure une propriété `ExpirationDate` (nullable, car les NonFoodArticles n'en ont pas besoin).
2. Met à jour le Use Case et le Controller d'approvisionnement pour passer cette date au domaine uniquement si l'article est de type alimentaire.
3. Modifie `ArticleResponseDto` pour inclure le stock vendable mis à jour, et potentiellement un booléen `HasExpiringBatches` ou la liste simplifiée des lots pour l'affichage.

Spécifications Frontend (React/TypeScript) :
1. Met à jour les interfaces TypeScript pour correspondre aux nouveaux DTOs (ajout de `expirationDate?: string` dans le payload d'approvisionnement).
2. Modifie le composant `StockModal.tsx` (ou le formulaire d'approvisionnement) :
   - Ajoute un rendu conditionnel : si l'article sélectionné est un `FoodArticle`, affiche un champ `<input type="date">` obligatoire pour la DLC.
   - Si c'est un `NonFoodArticle`, masque ce champ.
3. Assure-toi que la liste des articles affiche bien le stock calculé (le stock vendable) renvoyé par le backend.

Contraintes :
Garde le code propre et respecte strictement le DDD. L'API et le Frontend ne font que transporter la date ; toute la logique de tri et de consommation des lots DOIT rester encapsulée dans `FoodArticle`.

</details>

<details>
<summary>PROMPT 10 : AFFICHAGE ET MODIFICATION DES LOTS (BATCHES)</summary>

L'objectif est d'exposer les lots (FoodBatch) au frontend pour les articles alimentaires, et de permettre la modification de leur DLC (Date Limite de Consommation) en respectant l'encapsulation de l'Agrégat.

Spécifications Backend - Couche Domain :
1. Dans l'entité `FoodBatch`, ajoute une méthode `ChangeExpirationDate(DateTime newDate)` qui met à jour la propriété.
2. Dans l'Agrégat `FoodArticle`, ajoute une méthode `UpdateBatchExpirationDate(Guid batchId, DateTime newExpirationDate)`. Cette méthode doit chercher le lot correspondant dans la collection interne `_batches`. Si le lot n'existe pas, lance une `DomainException`. S'il existe, appelle sa méthode `ChangeExpirationDate`.

Spécifications Backend - Couche Application & API :
1. Modifie `ArticleResponseDto` (ou crée un `FoodArticleDetailDto`) pour qu'il inclue la liste des lots : `List<BatchDto> Batches` (contenant Id, RemainingQuantity, ExpirationDate).
2. Crée un `UpdateBatchDlcDto` contenant `DateTime NewExpirationDate`.
3. Ajoute un nouvel endpoint dans le contrôleur : `PUT /api/articles/{ean}/batches/{batchId}/dlc` qui prend ce DTO en corps de requête. Le Use Case appellera `article.UpdateBatchExpirationDate(...)` puis sauvegardera l'agrégat via le Repository.

Spécifications Frontend (React/TypeScript) :
1. Met à jour les interfaces TypeScript pour inclure le tableau de `batches` dans le type `FoodArticle`.
2. Ajoute une fonction dans `articleService.ts` pour appeler le nouvel endpoint PUT.
3. Crée un nouveau composant `BatchManagerModal.tsx` (ou intègre-le dans la modale existante) :
   - Ce composant reçoit un `FoodArticle` en props.
   - Il affiche un tableau listant les lots actuels (Quantité restante, DLC actuelle).
   - Sur chaque ligne, ajoute un bouton "Modifier DLC" qui transforme la cellule de la date en un champ `<input type="date">` avec un bouton de validation.
   - À la validation, appelle l'API et rafraîchis la liste des articles pour mettre à jour l'affichage.

Contraintes :
Respect absolu de l'architecture hexagonale. L'API ne doit pas interagir avec `FoodBatch` directement, elle doit passer l'EAN et l'Id du lot au Use Case, qui charge l'Agrégat `FoodArticle` complet pour effectuer la modification.

</details>

<details>
<summary>PROMPT 11 : CORRECTION PERSISTANCE DES LOTS ET CRÉATION AVEC LOT INITIAL</summary>

L'objectif est de corriger un bug de persistance des identifiants de `FoodBatch` en base de données, et d'ajuster le flux de création d'un article alimentaire pour accepter un lot initial optionnel.

Spécifications Backend - Couche Domain :
1. Modifie le constructeur de `FoodArticle` (ou crée une méthode factory) pour accepter de façon optionnelle une `initialQuantity` (int?) et une `initialExpirationDate` (DateTime?). Si elles sont fournies, crée immédiatement un `FoodBatch` et ajoute-le à la collection `_batches`.
2. Vérifie que la méthode `AddProvisioning(int quantity, DateTime expirationDate)` de `FoodArticle` instancie bien un NOUVEAU `FoodBatch` et l'ajoute à la collection interne à chaque appel.

Spécifications Backend - Couche Infrastructure (Le correctif de persistance) :
1. Corrige le mapping de la base de données (ex: dans `StockManagementDbContext` ou les classes `IEntityTypeConfiguration` d'Entity Framework).
2. Assure-toi que la relation entre `FoodArticle` et `FoodBatch` est correctement configurée pour persister l'Id du lot. Utilise `.OwnsMany(a => a.Batches)` ou `.HasMany(...)` en précisant bien le backing field `.HasField("_batches")` pour que l'ORM puisse lire et écrire dans la collection privée de l'Agrégat.

Spécifications Backend - Couche Application & API :
1. Modifie le DTO de création d'article (`CreateArticleDto`) pour ajouter `InitialQuantity` (int?) et `InitialExpirationDate` (DateTime?).
2. Met à jour le Use Case de création pour passer ces paramètres au constructeur de `FoodArticle` si l'article est périssable.

Spécifications Frontend (React/TypeScript) :
1. Modifie le composant de création d'article (le formulaire) :
   - Si l'utilisateur sélectionne le type "Alimentaire", affiche deux champs optionnels supplémentaires : "Quantité initiale (Lot 1)" et "DLC initiale".
   - Met à jour le payload envoyé à l'API (`createArticle`) pour inclure ces champs.

</details>

<details>
<summary>PROMPT 13 : AUDIT ARCHITECTURAL STRICT (DDD & HEXAGONAL)</summary>

Agis comme un Architecte Logiciel Senior et un puriste du Domain-Driven Design.
Ton objectif est de scanner l'intégralité du code de ce projet (Backend C# et Frontend React) et de produire un rapport d'audit strict concernant le respect de l'Architecture Hexagonale et du DDD.

Lis en priorité les règles définies dans `ARCHITECTURE.md` (ou `.agents/context/architecture.md`) si elles sont disponibles.

Analyse le code et vérifie IMPÉRATIVEMENT les points suivants :

1. Architecture Hexagonale (Sens des dépendances) :
- Le projet `Domain` a-t-il des dépendances externes (NuGet, Entity Framework, ASP.NET) ? (C'est strictement interdit).
- Le projet `Application` dépend-il d'autre chose que du `Domain` ?
- L'API fait-elle appel directement à l'Infrastructure ou à la base de données sans passer par l'Application (Use Cases/Interfaces) ?
- Les interfaces (Ports) sont-elles bien définies dans le Domain/Application et implémentées dans l'Infrastructure ?

2. Domain-Driven Design (Qualité du modèle) :
- Modèle Anémique : Les entités (`Article`, `FoodArticle`, `FoodBatch`) ont-elles des `setters` publics ou des collections modifiables directement (ex: `List<T>` au lieu de `IReadOnlyCollection<T>`) ?
- Logique métier fuite : Y a-t-il de la logique de calcul de stock ou de TVA dans les Controllers, les Services applicatifs ou le Frontend ? (Toute cette logique doit être dans les Entités).
- Obsession des primitives (Primitive Obsession) : L'EAN-13 et les autres concepts métiers clés utilisent-ils bien leurs Value Objects respectifs au lieu de simples `string` ou `int` ?

3. Responsabilité du Frontend :
- Le Frontend contient-il des règles métiers (ex: vérification de la DLC pour cacher un bouton) qui devraient être gérées par l'API via les DTOs ?

Génère un rapport d'audit en Markdown structuré ainsi :
- 🟢 PASS : Ce qui a été parfaitement implémenté.
- 🟠 WARNING : Ce qui respecte l'architecture mais pourrait être plus élégant.
- 🔴 FAIL (Violations) : Les fuites de logique ou mauvaises dépendances.
- 🛠️ PLAN D'ACTION : Les instructions exactes (ou le code) pour corriger chaque "FAIL".

</details>

<details>
<summary>PROMPT 14 : FIX CRITIQUE - INVENTAIRE ALIMENTAIRE ET VALUE OBJECTS</summary>

L'objectif est de corriger la désynchronisation de l'inventaire dans l'agrégat `FoodArticle` et de rapatrier la logique métier encapsulée.

Spécifications Domain :
1. Crée un Value Object `ExpirationDate` qui valide que la date fournie a du sens (ex: pas de date passée de plus de 10 ans) et contient une méthode `IsExpired(DateTime currentDate)`. Remplaçant les `DateTime` de `FoodBatch`.
2. Dans `Article.cs`, passe la méthode `PerformInventory` en `virtual`.
3. Dans `FoodArticle.cs`, surcharge (override) `PerformInventory`. L'inventaire générique ne fonctionne pas ici.
   - Modifie la conception : un inventaire alimentaire DOIT prendre en paramètre le détail des lots comptés. Crée un record `BatchInventoryCount(Guid BatchId, int CountedQuantity)`.
   - La méthode `PerformInventory(IEnumerable<BatchInventoryCount> countedBatches)` doit réinitialiser/mettre à jour la liste interne `_batches` en fonction du comptage physique réel, PUIS ajouter un mouvement d'ajustement global dans l'historique pour garder la cohérence.

Spécifications Application & API :
1. Ajoute une interface (Port Entrant) `IArticleService` dans la couche Application, et fais-la implémenter par `ArticleService`. L'API (`ArticlesController`) doit injecter `IArticleService` et non plus l'implémentation concrète.
2. Nettoie l'API : Retire toute référence (`using`) au projet `Domain` dans le contrôleur ou les contrats HTTP. Utilise uniquement les DTOs.

</details>

<details>
<summary>PROMPT 15 : FIX ARCHITECTURE - FACTORIES ET HATEOAS (CAPACITÉS DTO)</summary>

L'objectif est de purger la couche Application et le Frontend de toute règle métier.

Spécifications Domain (Factories) :
1. Crée une classe `ArticleFactory` dans le Domain. Déplace TOUTE la logique de validation de `ArticleService` vers cette factory (vérification des combinaisons valides, règles de création selon le type de produit).
2. `ArticleService` ne doit plus faire de `if/switch` sur les types d'articles pour valider la création. Il appelle simplement `ArticleFactory.Create(...)`.

Spécifications Application (Enrichissement des DTOs) :
1. Modifie `ArticleResponseDto` pour exposer explicitement les capacités (capabilities) de l'article pour le Frontend :
   - `bool CanBeSold` (déduit depuis le Domain)
   - `int MaximumSaleQuantity` (déduit depuis le stock vendable)
   - `bool RequiresExpirationDate` (true pour FoodArticle, false sinon)
   - `bool IsExpired` (exposé au niveau du BatchDto)

Spécifications Frontend :
1. Supprime toute logique métier dans React (`StockModal.tsx`, `ArticleList.tsx`, etc.).
2. Le bouton de vente ou l'input de quantité maximale doit se baser UNIQUEMENT sur `article.canBeSold` et `article.maximumSaleQuantity` fournis par l'API.
3. Le champ `<input type="date">` lors de l'approvisionnement doit s'afficher conditionnellement en lisant UNIQUEMENT `article.requiresExpirationDate`.

</details>

<details>
<summary>PROMPT 16 : AUDIT FINAL ET GÉNÉRATION DU LIVRABLE (README)</summary>

Agis comme un Tech Lead intransigeant. Réalise un audit final de l'ensemble de la solution `StockManagement` (Backend C# et Frontend React) pour confirmer que les correctifs précédents ont bien été appliqués.

Vérifie spécifiquement ces 4 points critiques :
1. Résolution des bugs de l'agrégat : L'inventaire de `FoodArticle` utilise-t-il bien le détail des lots (BatchInventoryCount) ? La date de péremption utilise-t-elle bien un Value Object `ExpirationDate` ?
2. Nettoyage de l'Application : L'API injecte-t-elle bien l'interface `IArticleService` ? `ArticleService` délègue-t-il bien la validation des règles de création à une `ArticleFactory` située dans le Domain ?
3. Capacités Frontend : Le Frontend React est-il totalement purgé de ses règles métiers ? Les composants déduisent-ils leur affichage (boutons désactivés, champs masqués) EXCLUSIVEMENT grâce aux booléens fournis par les DTOs (`CanBeSold`, `RequiresExpirationDate`) ?
4. Isolation (Règle d'or) : Confirme une dernière fois qu'il n'y a AUCUNE dépendance externe (Entity Framework, ASP.NET) dans le projet Domain et que l'API ne référence plus directement le Domain dans ses usings.

Si tu trouves la moindre erreur (🔴 FAIL), arrête-toi et donne-moi le code pour corriger.

Si et seulement si tout est validé (🟢 PASS complet), génère le contenu complet du fichier `README.md` demandé dans l'énoncé.
Ce README doit contenir :
- Mes choix et hypothèses (notamment l'utilisation du DDD, la gestion de l'historique des mouvements, l'algorithme FEFO avec les lots, et le fait que l'EAN est saisi et non généré).
- L'IA utilisée (Précise le modèle que nous utilisons) et l'usage que j'en ai fait (Génération de code pilotée par une démarche d'architecture stricte via des agents).
- Le temps passé (indique une estimation cohérente avec le travail fourni).
- Les commandes exactes pour lancer le backend (.NET) et le frontend (npm/Vite) ou Docker si nous l'avons configuré.

</details>


## Temps passé

Estimation du temps total consacré à l'analyse, à la conception, aux correctifs,
à la reprise de l'inventaire alimentaire, au nettoyage du frontend et aux
validations finales : **environ 5 h 30**.
