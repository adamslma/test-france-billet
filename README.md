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

- SDK .NET 8
- Node.js et npm compatibles avec les dépendances du projet

Aucune configuration Docker n'est fournie. SQLite ne nécessite pas de service
externe : la base `stock-management.db` est initialisée automatiquement au
démarrage de l'API.

## Lancer le projet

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

Le développement et l'audit ont été assistés par **OpenAI Codex basé sur
GPT-5.6 Sol, l'IA a été utilisée pour analyser l'ensemble du backend C# et du
frontend React, identifier les violations DDD/hexagonales, proposer et générer
les correctifs, puis vérifier les dépendances et les builds.

La génération de code a été pilotée par une démarche d'architecture stricte via
des agents : invariants d'abord dans le Domain, orchestration dans l'Application,
adaptateurs dans l'Infrastructure et DTOs de capacités pour garder React sans
règle métier.

## Temps passé

Estimation du temps total consacré à l'analyse, à la conception, aux correctifs,
à la reprise de l'inventaire alimentaire, au nettoyage du frontend et aux
validations finales : **environ 5 heures**.
