# Architecture d'ImmoSphere

Ce document présente l'architecture technique de l'application, les responsabilités de ses composants et leurs interactions. Il distingue l'organisation logique du code de l'organisation physique des services lors du déploiement.

## 1. Architecture générale

ImmoSphere repose sur une architecture **N-Tier à trois tiers (3-Tier)** :

```mermaid
flowchart TB
    U["Utilisateur"]
    P["Tier présentation — Angular"]
    B["Tier applicatif — ASP.NET Core"]
    D[("Tier données — PostgreSQL")]
    E["Services externes"]
    F["Stockage des fichiers"]

    U --> P
    P <-->|"API REST · HTTP(S) · JSON"| B
    B <-->|"Entity Framework Core / Npgsql"| D
    B <-->|"Appels HTTP et SMTP"| E
    B <--> F
```

| Tier | Technologie | Responsabilité |
| --- | --- | --- |
| Présentation | Angular 21, TypeScript, HTML et SCSS | Afficher les données, gérer les interactions et appeler l'API. |
| Applicatif | ASP.NET Core 10, C# | Exposer les fonctionnalités, appliquer les règles métier et gérer les accès aux ressources. |
| Données | PostgreSQL 17 | Assurer la persistance des données relationnelles. |

Le navigateur ne communique pas directement avec PostgreSQL. L'API constitue le point d'accès aux données métier et aux opérations qui nécessitent les services du backend.

Cette séparation permet de développer et de déployer le frontend indépendamment du backend, de centraliser le traitement des données et de faire évoluer l'interface sans coupler Angular au schéma de la base de données. Le backend reste une seule application déployable, organisée en plusieurs projets .NET : il ne s'agit pas d'une architecture microservices.

## 2. Organisation du dépôt

```text
immosphere/
├── backend/
│   └── ImmoSphere/
│       ├── ImmoSphere.Api/
│       ├── ImmoSphere.Domain/
│       ├── ImmoSphere.Infrastructure/
│       ├── test/
│       ├── ImmoSphere.sln
│       ├── compose.yaml
│       └── Dockerfile
├── frontend/
│   ├── src/
│   ├── public/
│   ├── environments/
│   ├── Dockerfile
│   └── nginx.conf
├── docs/
├── .gitlab-ci.yml
└── README.md
```

## 3. Frontend

L'interface utilisateur est une application monopage (SPA) développée avec Angular 21. Elle est organisée par fonctionnalités plutôt que par type de fichier à l'échelle de toute l'application.

### Organisation de `frontend/src/app`

| Dossier | Responsabilité |
| --- | --- |
| `core/` | Services et éléments transversaux, notamment la gestion de la langue. |
| `features/` | Fonctionnalités métier et leurs pages, composants, services d'accès aux données et modèles. |
| `layout/` | Structures communes des pages : en-tête, pied de page et espaces de gestion. |
| `shared/` | Composants, modèles, utilitaires et services réutilisés par plusieurs fonctionnalités. |

Les fonctionnalités sont notamment regroupées dans `properties/`, `publish-property/`, `auth/`, `appointments/`, `agency-management/`, `notary-management/` et `admin/`.

À l'intérieur d'une fonctionnalité, les dossiers `pages/`, `components/`, `data-access/`, `guards/` ou `utils/` sont utilisés lorsque la fonctionnalité en a besoin. Cette structure évite de placer l'ensemble des appels HTTP ou des pages dans un répertoire global unique.

### Navigation et accès aux données

- [`app.routes.ts`](../frontend/src/app/app.routes.ts) définit les routes, les layouts et les protections de navigation. De nombreuses pages sont chargées à la demande avec `loadComponent`.
- [`app.config.ts`](../frontend/src/app/app.config.ts) configure le routeur, `HttpClient`, les intercepteurs d'authentification et le système de traduction.
- Les services `data-access` utilisent `HttpClient` pour communiquer avec l'API et RxJS pour traiter les opérations asynchrones.
- Les guards limitent la navigation vers certains espaces (utilisateur authentifié, administrateur, gestionnaire d'agence ou notaire), mais le contrôle d'accès effectif des opérations protégées est assuré par le backend.
- Les fichiers `environments/` définissent, selon l'environnement, l'adresse de l'API et le mode d'authentification attendu.

### Bibliothèques principales

| Bibliothèque | Utilisation dans le projet |
| --- | --- |
| Angular Router | Navigation et chargement des pages |
| RxJS | Flux asynchrones et requêtes HTTP |
| Leaflet | Cartographie et localisation des biens |
| Photo Sphere Viewer | Affichage des panoramas à 360° et prise en charge du gyroscope |
| ngx-translate | Traduction de l'interface en français, néerlandais, allemand et anglais |
| Vitest | Tests du frontend |

## 4. Backend

Le backend est une application ASP.NET Core 10. Les projets qui composent la solution sont organisés selon leurs responsabilités : exposition HTTP, logique métier et infrastructure technique.

### `ImmoSphere.Api`

Ce projet constitue le point d'entrée de l'application ASP.NET Core. Il contient :

- `Controllers/` : endpoints HTTP, réception des requêtes et construction des réponses.
- `Dtos/` et `Mappers/` : objets d'échange et conversion des données exposées par l'API.
- `Security/`, `Middlewares/` et `Errors/` : mécanismes transversaux de sécurité, de traitement des requêtes et des erreurs.
- `Services/` : services liés à l'hébergement de l'API et certaines opérations applicatives.
- [`Program.cs`](../backend/ImmoSphere/ImmoSphere.Api/Program.cs) : configuration de l'application, enregistrement des dépendances, initialisation des données et pipeline HTTP.

### `ImmoSphere.Domain`

Ce projet contient principalement les concepts métier, les règles de gestion et les contrats utilisés par les autres projets.

| Dossier | Responsabilité |
| --- | --- |
| `Core/` | Modèles métier et règles associées aux biens, agences, abonnements, avis, notaires, etc. |
| `Services/` | Services métier mettant en œuvre les opérations de l'application. |
| `Services/Interfaces/` | Contrats de services. |
| `Repository/` | Interfaces des opérations de persistance et d'accès aux données. |
| `Exceptions/` | Exceptions propres au domaine. |

Le domaine ne possède pas de référence de projet vers l'API ou l'infrastructure. Il peut ainsi exprimer ses règles sans avoir à connaître les contrôleurs HTTP ou le `DbContext` d'Entity Framework Core.

### `ImmoSphere.Infrastructure`

Ce projet fournit les implémentations des opérations techniques nécessaires au domaine et à l'API :

| Dossier | Responsabilité |
| --- | --- |
| `Persistence/` | DbContext, entités EF Core, configurations, migrations et seeders. |
| `Repositories/` | Implémentations des contrats d'accès aux données. |
| `Mappers/` | Conversion entre modèles de persistance et modèles métier. |
| `Identity/` | Intégration de la gestion des identités ASP.NET Core. |
| `Storage/` | Stockage local des photos et autres fichiers. |
| `Services/` | Services techniques, dont l'envoi de courriels et la passerelle de paiement simulée. |
| `Connectivity/`, `Cloudinary/`, `Financement/` | Intégrations avec les fournisseurs de données et de services externes. |

### Dépendances entre projets .NET

Le diagramme suivant représente les références de projets (`ProjectReference`), et non le sens des échanges HTTP ou des appels à la base de données.

```mermaid
flowchart TD
    API["ImmoSphere.Api"]
    DOM["ImmoSphere.Domain"]
    INF["ImmoSphere.Infrastructure"]

    API --> DOM
    API --> INF
    INF --> DOM
```

L'API assemble les implémentations de l'infrastructure et les services du domaine à l'aide du conteneur d'injection de dépendances ASP.NET Core. Par exemple, [`BienService`](../backend/ImmoSphere/ImmoSphere.Domain/Services/BienService.cs) dépend du contrat [`IBienRepository`](../backend/ImmoSphere/ImmoSphere.Domain/Repository/IBienRepository.cs), dont l'implémentation est [`BienRepository`](../backend/ImmoSphere/ImmoSphere.Infrastructure/Repositories/BienRepository.cs).

Cette utilisation du pattern Repository et de l'injection de dépendances favorise la séparation des responsabilités et facilite les tests unitaires. La séparation n'est toutefois pas systématique dans le code actuel : certains contrôleurs accèdent directement à des éléments d'infrastructure, comme `BiensListeController`, qui utilise `ApplicationDbContext`. Il s'agit d'une architecture en couches avec des dépendances identifiées, et non d'une application stricte de tous les principes de la Clean Architecture.

## 5. Exemple de communication : création d'un brouillon d'annonce

Le parcours de publication utilise `PublicationWorkspaceApi` pour conserver les modifications locales et les synchroniser avec le serveur. Lors de la synchronisation d'un nouveau brouillon, `PublishPropertyApiService` envoie une requête à l'endpoint de création.

```mermaid
sequenceDiagram
    participant F as Frontend Angular
    participant C as BienController
    participant S as BienService
    participant R as BienRepository
    participant DB as PostgreSQL

    F->>C: POST /api/biens
    C->>S: CreateDraftAsync
    S->>R: Récupérer les données du quota
    R->>DB: Lire le profil et les annonces
    DB-->>R: Données du quota
    R-->>S: Résultat
    alt Quota autorisé
        S->>R: CreateDraftAsync
        R->>DB: Enregistrer le brouillon
        DB-->>R: Enregistrement effectué
        R-->>S: Identifiant du bien
        S-->>C: Brouillon créé
        C-->>F: HTTP 201 — identifiant et statut
    else Quota atteint
        S-->>C: Quota atteint
        C-->>F: HTTP 409 — conflit
    end
```

Ce scénario simplifié illustre le cheminement d'une opération entre les trois tiers. Il présente le cas d'un utilisateur authentifié dont le profil et les types du bien et de transaction sont valides. D'autres erreurs sont également traitées par le backend.

Les règles de création et de quota sont exécutées côté serveur. Les contrôles effectués par le frontend servent à guider l'utilisateur, mais ne remplacent pas ces règles.

## 6. Persistance et stockage

### Base de données relationnelle

La persistance est assurée par PostgreSQL 17 et Entity Framework Core, via le fournisseur Npgsql. [`ApplicationDbContext`](../backend/ImmoSphere/ImmoSphere.Infrastructure/Persistence/ApplicationDbContext.cs) centralise l'accès aux entités et étend `IdentityDbContext` pour intégrer les comptes et les rôles.

Les entités de persistance, leurs relations et leurs contraintes sont définies dans `Persistence/Entities` et `Persistence/Configurations`. Les migrations versionnées dans `Persistence/Migrations` permettent de faire évoluer le schéma avec le code source.

Le modèle comprend notamment les biens, les utilisateurs, les agences, les abonnements, les avis, les rendez-vous et les associations notariales. Le compte technique ASP.NET Core Identity est séparé du profil métier de l'utilisateur, auquel il est associé.

En développement, l'API applique les migrations en attente et initialise les données de référence lors du démarrage. Le chargement des comptes et des données de démonstration dépend de la configuration locale. Pour les opérations manuelles, consulter [MIGRATIONS.md](MIGRATIONS.md).

### Fichiers et médias

Les photos, panoramas à 360°, certificats PEB et documents additionnels des biens sont gérés par les services de stockage local du backend. Les fichiers sont placés sous le répertoire web `wwwroot` selon leur catégorie ; la base conserve notamment les références et métadonnées associées.

Ce stockage doit être distingué de celui de PostgreSQL. En production, la conservation de ces fichiers lors du renouvellement des conteneurs dépend de la configuration de stockage persistante du serveur.

## 7. Authentification et sécurité

La gestion des comptes, des mots de passe et des rôles s'appuie sur ASP.NET Core Identity. L'API utilise des jetons JWT pour authentifier les requêtes. Les services métier et endpoints concernés appliquent les contrôles d'accès, notamment selon le rôle et la relation de l'utilisateur avec la ressource demandée.

Deux modes d'authentification sont prévus dans le code :

| Mode | Fonctionnement |
| --- | --- |
| Cookies de session | Le JWT est transmis par un cookie `HttpOnly`. L'intercepteur Angular récupère un jeton CSRF pour les requêtes de modification ; le middleware de l'API vérifie ce jeton pour les sessions par cookie. Ce mode est activé dans la configuration de développement. |
| Bearer JWT | Angular ajoute le JWT à l'en-tête `Authorization` des requêtes visant l'API. Le service de jeton utilise `sessionStorage` ou `localStorage` selon l'option de mémorisation. La configuration Angular de production sélectionne actuellement ce mode. |

Les mécanismes transversaux du backend comprennent également une politique CORS pour Angular en local, des limites de fréquence sur certaines opérations sensibles, la vérification des suspensions de comptes et la journalisation Serilog. Les identifiants et clés propres à un environnement doivent rester hors des fichiers de code versionnés ; les instructions de configuration locale sont dans [INSTALLATIONS.md](INSTALLATIONS.md).

Les modes ci-dessus décrivent le code et les configurations versionnés ; la configuration effective du serveur de production peut être surchargée lors du déploiement.

## 8. Intégrations et tâches de fond

Le backend utilise des clients HTTP et des services dédiés pour communiquer avec des fournisseurs externes. Les dépendances sont notamment enregistrées dans [`DependencyInjection.cs`](../backend/ImmoSphere/ImmoSphere.Infrastructure/DependencyInjection.cs) et dans `Program.cs`.

| Service | Responsabilité |
| --- | --- |
| BeSt Address | Recherche et géocodage des adresses belges |
| IBPT | Informations liées à la couverture internet des biens |
| Busibee | Vérification de données d'entreprises |
| Banque centrale européenne | Récupération des taux hypothécaires de référence pour la simulation de financement |
| Cloudinary | Retouche d'images par IA |
| SMTP / Mailpit | Envoi des courriels ; interception des messages en développement avec Mailpit |
| Passerelle de paiement simulée | Simulation des opérations de paiement ; il ne s'agit pas d'une intégration de paiement réelle dans la configuration actuelle du code. |

Les services hébergés ASP.NET Core exécutent également certaines tâches en arrière-plan, notamment l'expiration des demandes de modification de rendez-vous, les notifications liées aux rendez-vous et la vérification de la couverture internet après publication.

## 9. Architecture physique et déploiement

### Développement local

```mermaid
flowchart LR
    N["Navigateur"] -->|"localhost:4200"| A["Angular · npm start"]
    N -->|"localhost:5108"| API["ASP.NET Core · dotnet run"]
    subgraph Docker["Docker Compose"]
        PG[("PostgreSQL · port local 5433")]
        M["Mailpit · SMTP 1025 · Web 8025"]
    end
    API --> PG
    API --> M
```

Le frontend et l'API s'exécutent localement. [`compose.yaml`](../backend/ImmoSphere/compose.yaml) démarre PostgreSQL et Mailpit dans des conteneurs Docker. Voir [INSTALLATIONS.md](INSTALLATIONS.md) pour le guide de mise en service.

### Production

Les deux Dockerfiles du dépôt définissent des images indépendantes :

- [`frontend/Dockerfile`](../frontend/Dockerfile) : compilation Angular avec Node.js 24 et distribution de la SPA via Nginx (port interne 80).
- [`backend/ImmoSphere/Dockerfile`](../backend/ImmoSphere/Dockerfile) : publication de l'API .NET 10, génération d'un bundle de migrations autonome et exécution via l'image ASP.NET Core (port interne 8080).

```mermaid
flowchart TB
    U["Navigateur"] -->|"HTTPS"| E["Point d'entrée du serveur"]
    subgraph VPS["Environnement de production"]
        FE["Conteneur frontend · Nginx"]
        BE["Conteneur backend · ASP.NET Core"]
        PG[("PostgreSQL")]
        E -->|"Application web"| FE
        E -->|"Requêtes API et ressources backend"| BE
        BE --> PG
    end
```

Ce diagramme représente les composants et le routage attendu. Le frontend de production utilise une URL d'API relative à son origine. La configuration Nginx versionnée dans le frontend sert uniquement la SPA ; le routage vers l'API ainsi que la configuration HTTPS et des volumes relèvent de l'environnement du serveur, qui n'est pas entièrement versionné dans ce dépôt.

### Intégration et déploiement continus

La pipeline GitLab est définie dans [`.gitlab-ci.yml`](../.gitlab-ci.yml) et comprend trois étapes :

```mermaid
flowchart LR
    A["Build frontend et backend"] --> B["Publication des images Docker"]
    B --> C["Déploiement sur le VPS"]
```

| Étape | Fonctionnement |
| --- | --- |
| `build` | Restaure les dépendances, compile le frontend et le backend et vérifie que le modèle EF Core correspond aux migrations versionnées. |
| `publish` | Construit les deux images Docker et les publie dans le registre GitLab avec le tag de version. |
| `deploy` | Déclenche le script de déploiement configuré sur le VPS par SSH, après publication des deux images. |

La pipeline s'exécute notamment sur les Merge Requests, la branche `main` et les tags au format `vX.Y.Z`. La publication et le déploiement sont réservés aux tags de version protégés. Le détail de la configuration du serveur distant est distinct de la pipeline versionnée.

## 10. Tests et évolutivité

Le backend sépare ses tests en trois projets MSTest :

- `ImmoSphere.Domain.Tests` : règles et services métier.
- `ImmoSphere.Infrastructure.Tests` : implémentations techniques et accès aux données, notamment avec EF Core InMemory et des tests PostgreSQL conditionnés par la variable `IMMOSPHERE_TEST_POSTGRES`.
- `ImmoSphere.Api.Tests` : contrôleurs et comportements de l'API.

Le frontend contient des fichiers `.spec.ts` associés à ses composants, services et utilitaires, exécutés avec Vitest. La pipeline actuelle compile les projets mais ne comporte pas de commande dédiée à l'exécution des tests.

Pour conserver une architecture cohérente au fil des évolutions, privilégier les contrats du domaine pour isoler les opérations techniques, conserver les règles métier côté backend, centraliser les appels HTTP dans les services `data-access` et versionner les changements de schéma sous forme de migrations.

[Retour au README principal](../README.md)
