# Tests d'ImmoSphere

Ce document explique l'organisation des tests, les commandes permettant de les exécuter et les vérifications recommandées avant une Merge Request ou une livraison en production.

Les commandes sont prévues pour PowerShell, depuis la racine du dépôt, sauf lorsqu'un autre répertoire est indiqué. Pour démarrer les services locaux et l'application, consulter [INSTALLATIONS.md](INSTALLATIONS.md).

## 1. Organisation des tests

### Backend (.NET 10 / MSTest)

Les tests backend sont regroupés sous `backend/ImmoSphere/test/`. Ils utilisent MSTest avec `Microsoft.NET.Test.Sdk` et sont inclus dans la solution `ImmoSphere.sln`.

| Projet de tests | Responsabilité | Exemples |
| --- | --- | --- |
| `ImmoSphere.Domain.Tests` | Règles métier, modèles et services du domaine. | Calcul du PEB, quotas, abonnements, disponibilités ou avis. |
| `ImmoSphere.Api.Tests` | Comportement des contrôleurs, DTO et mappers. | Authentification, création d'un brouillon et contrôles d'accès. |
| `ImmoSphere.Infrastructure.Tests` | Repositories, persistance, mappers, intégrations, services techniques et seeders. | PostgreSQL, rendez-vous, traitement des photos, clients BeSt/IBPT et taux BCE. |

Les tests du domaine et de l'API emploient notamment des doublures de contrats ou de services. Les tests de contrôleurs ne constituent pas systématiquement des tests HTTP de bout en bout. L'infrastructure utilise EF Core InMemory pour certains scénarios, des clients HTTP simulés pour certaines intégrations, et PostgreSQL réel pour les tests qui nécessitent les comportements relationnels de la base.

Exemples de fichiers existants :

- [`ClassePerformanceEnergetiqueTest.cs`](../backend/ImmoSphere/test/ImmoSphere.Domain.Tests/Core/Bien/ClassePerformanceEnergetiqueTest.cs) : tests paramétrés des barèmes énergétiques régionaux.
- [`BienControllerTest.cs`](../backend/ImmoSphere/test/ImmoSphere.Api.Tests/Controllers/BienControllerTest.cs) : comportement des endpoints de gestion des biens.
- [`RendezVousRepositoryTest.cs`](../backend/ImmoSphere/test/ImmoSphere.Infrastructure.Tests/Repositories/RendezVousRepositoryTest.cs) : scénarios nécessitant PostgreSQL.

### Frontend (Angular / Vitest)

Les tests sont placés à côté des fonctionnalités dans `frontend/src/app/`, avec des fichiers `*.spec.ts`. Le builder de tests est `@angular/build:unit-test`, déclaré dans `frontend/angular.json`, et utilise Vitest avec l'environnement de DOM simulé fourni par jsdom.

Ils portent notamment sur :

- Les composants et leurs interactions.
- Les services, modèles et stores d'accès aux données.
- Les guards, la traduction et les utilitaires.
- Les requêtes HTTP, à l'aide des outils de test Angular tels que `HttpTestingController`.

Par exemple, [`publish-property-api.service.spec.ts`](../frontend/src/app/features/publish-property/data-access/publish-property-api.service.spec.ts) vérifie les requêtes de publication, leurs paramètres et les réponses simulées sans appeler une API réelle.

## 2. Prérequis

| Outil ou service | Utilisation |
| --- | --- |
| SDK .NET 10 | Restauration, compilation et exécution des tests backend. |
| Node.js 24 et npm | Installation des dépendances et exécution des tests Angular. |
| Docker / PostgreSQL | Uniquement pour les tests qui nécessitent réellement PostgreSQL et pour les scénarios fonctionnels en local. |
| Données de démonstration locales (facultatif) | Vérifications manuelles de l'application, sans utiliser des données de production. |

Il n'est pas nécessaire de lancer l'API et Angular pour exécuter les tests unitaires des deux applications. Les tests PostgreSQL nécessitent en revanche une connexion à une base de test, décrite à l'étape 4.

## 3. Exécuter les tests backend

### Tous les projets de tests

```powershell
dotnet test backend/ImmoSphere/ImmoSphere.sln --configuration Release
```

`dotnet test` restaure et compile les projets lorsque nécessaire, puis exécute les tests. Si `IMMOSPHERE_TEST_POSTGRES` n'est pas configurée, les tests qui requièrent cette variable sont déclarés non concluants ou ignorés.

Pour une exécution qui exclut explicitement les tests marqués `PostgreSQL` :

```powershell
dotnet test backend/ImmoSphere/ImmoSphere.sln --configuration Release --filter "TestCategory!=PostgreSQL"
```

### Exécuter uniquement un projet

```powershell
dotnet test backend/ImmoSphere/test/ImmoSphere.Domain.Tests/ImmoSphere.Domain.Tests.csproj --configuration Release
dotnet test backend/ImmoSphere/test/ImmoSphere.Api.Tests/ImmoSphere.Api.Tests.csproj --configuration Release
dotnet test backend/ImmoSphere/test/ImmoSphere.Infrastructure.Tests/ImmoSphere.Infrastructure.Tests.csproj --configuration Release --filter "TestCategory!=PostgreSQL"
```

Il est également possible de cibler une classe ou un test par son nom complet. Exemple avec la classe de tests PEB :

```powershell
dotnet test backend/ImmoSphere/test/ImmoSphere.Domain.Tests/ImmoSphere.Domain.Tests.csproj --filter "FullyQualifiedName~ClassePerformanceEnergetiqueTest"
```

Pour lister les tests détectés sans les exécuter :

```powershell
dotnet test backend/ImmoSphere/ImmoSphere.sln --list-tests
```

Après une compilation réussie dans la même configuration (`Release` dans cet exemple), `--no-build --no-restore` peut être ajouté pour réutiliser les binaires existants. Ne pas utiliser cette option si le code a changé depuis le dernier build.

## 4. Tests d'intégration PostgreSQL

Certains tests d'infrastructure ont la catégorie MSTest `PostgreSQL`, notamment `RendezVousRepositoryTest` et `RetouchePhotoIaServiceTest`. Ils nécessitent un serveur PostgreSQL réel, car EF Core InMemory ne reproduit pas l'ensemble des comportements d'une base relationnelle, des contraintes et des requêtes PostgreSQL.

Ces tests utilisent la variable `IMMOSPHERE_TEST_POSTGRES`, créent des bases temporaires nommées `immosphere_test_<identifiant>` et prévoient leur suppression lors du nettoyage des tests. Le compte utilisé doit donc avoir le droit de créer et de supprimer ces bases de test.

**Ne jamais fournir une connexion de production.** Utiliser un PostgreSQL local ou une instance exclusivement dédiée aux tests. L'arrêt forcé d'un test peut laisser une base temporaire à examiner avant nettoyage.

### Démarrer le PostgreSQL de développement

Si le Compose local et son fichier `.env` sont déjà configurés selon [INSTALLATIONS.md](INSTALLATIONS.md) :

```powershell
cd backend/ImmoSphere
docker compose up -d postgres
docker compose exec postgres pg_isready -U immosphere -d immosphere_dev
cd ../..
```

### Exécuter uniquement les tests PostgreSQL

Renseigner la variable dans le terminal avec le mot de passe du PostgreSQL local, puis lancer les tests de la catégorie correspondante :

```powershell
$postgresPassword = Read-Host "Mot de passe PostgreSQL local"
$env:IMMOSPHERE_TEST_POSTGRES = "Host=127.0.0.1;Port=5433;Database=postgres;Username=immosphere;Password=$postgresPassword"

try {
    dotnet test backend/ImmoSphere/test/ImmoSphere.Infrastructure.Tests/ImmoSphere.Infrastructure.Tests.csproj --configuration Release --filter "TestCategory=PostgreSQL"
} finally {
    Remove-Item Env:IMMOSPHERE_TEST_POSTGRES -ErrorAction SilentlyContinue
}
```

Les tests appliquent les migrations aux bases temporaires avant d'exécuter leurs scénarios. Ils n'ont pas besoin de mettre à jour la base `immosphere_dev` utilisée pour les démonstrations de l'application. Retirer la variable du terminal après les tests évite de réutiliser involontairement la connexion.

## 5. Exécuter les tests frontend

Depuis le dossier `frontend/` :

```powershell
cd frontend
npm ci
npm test -- --watch=false
```

`npm test` lance `ng test`. L'option `--watch=false` effectue une exécution unique et retourne le résultat des tests, ce qui convient à une validation ponctuelle ou automatisée.

Pour le développement interactif, relancer les tests lors des modifications du code :

```powershell
npm test -- --watch=true
```

Pour cibler un fichier de test précis :

```powershell
npm test -- --watch=false --include="src/app/features/publish-property/data-access/publish-property-api.service.spec.ts"
```

Pour lister les fichiers de tests détectés par Angular sans exécuter les tests :

```powershell
npm test -- --list-tests
```

Il n'est pas nécessaire de démarrer un navigateur ou une API réelle pour ces tests Vitest ; les appels réseau concernés sont simulés par les outils de test Angular. Une exécution de ces tests ne remplace pas une vérification réelle du site sur ordinateur ou smartphone.

## 6. Vérifier les compilations et les migrations

En plus des tests, reproduire lorsque nécessaire les contrôles de la pipeline GitLab.

Depuis la racine du dépôt :

```powershell
dotnet restore backend/ImmoSphere/ImmoSphere.sln
dotnet build backend/ImmoSphere/ImmoSphere.sln --configuration Release --no-restore
```

Si `dotnet-ef` 10 est installé comme indiqué dans [MIGRATIONS.md](MIGRATIONS.md), vérifier que le modèle EF Core correspond bien aux migrations :

```powershell
dotnet ef migrations has-pending-model-changes --project backend/ImmoSphere/ImmoSphere.Infrastructure --startup-project backend/ImmoSphere/ImmoSphere.Api --context ApplicationDbContext --configuration Release
```

Cette commande vérifie l'écart entre le modèle et les migrations ; elle n'applique aucune migration à la base.

Pour vérifier que le frontend se compile en production :

```powershell
cd frontend
npm ci
npm run build -- --configuration production
```

Une compilation réussie et une vérification EF Core réussie ne signifient pas que l'ensemble des tests applicatifs a été exécuté avec succès.

## 7. Vérifications fonctionnelles manuelles

Les scénarios de bout en bout sont à réaliser sur une installation locale ou un environnement de test, avec des comptes et des données de démonstration si nécessaire. La procédure de démarrage figure dans [INSTALLATIONS.md](INSTALLATIONS.md).

Checklist indicative, à adapter aux fonctionnalités modifiées :

| Fonctionnalité | Scénario à vérifier |
| --- | --- |
| Authentification | Inscription, confirmation du courriel via Mailpit, connexion et déconnexion ; accès refusé aux espaces non autorisés. |
| Recherche de biens | Recherche avec et sans filtres, cohérence des résultats et affichage cartographique. |
| Fiche d'annonce | Affichage des caractéristiques, photos, documents et visite à 360° lorsqu'ils sont disponibles. |
| Publication | Création d'un brouillon, enregistrement des champs et médias, publication si complète, refus des données invalides ou du quota dépassé. |
| Gestion des annonces et agences | Contrôles de propriété, de rôle et d'accès aux opérations de modification. |
| Rendez-vous | Consultation des disponibilités, réservation et gestion des conflits ou demandes de modification. |
| Favoris et avis | Enregistrement et suppression d'un favori ; mise à jour et affichage cohérent des avis selon les permissions. |
| Abonnements | Vérification des quotas et fonctionnalités ; tester le paiement simulé sans paiement réel. |
| Internationalisation | Changement entre les langues disponibles et affichage cohérent des traductions. |
| Adaptation mobile | Navigation, formulaires, interactions cartographiques et panoramas sur un écran plus petit. |

L'application doit rester testable en dehors des services externes autant que possible. Pour les intégrations nécessitant un compte (par exemple Cloudinary), utiliser un compte de développement autorisé ou les tests simulés existants plutôt que des identifiants de production.

Après une livraison, les contrôles de production doivent privilégier les opérations en lecture seule ou les comptes de test autorisés. Consulter [DEPLOYMENT.md](DEPLOYMENT.md) pour les vérifications après déploiement. Il n'existe pas actuellement de configuration de test navigateur de bout en bout (Playwright ou Cypress) versionnée dans ce dépôt.

## 8. Écrire et maintenir des tests

### Backend

- Placer le test dans le projet correspondant à la responsabilité testée.
- Utiliser `[TestClass]` et `[TestMethod]` de MSTest ; utiliser des `[DataRow]` pour les cas paramétrés.
- Organiser chaque test selon les étapes préparation, exécution et vérification (Arrange, Act, Assert).
- Simuler les dépendances externes lorsque le comportement technique réel ne fait pas partie du scénario testé.
- Couvrir les cas nominaux, les erreurs, les valeurs limites et les accès refusés lorsque la fonctionnalité le nécessite.

### Frontend

- Placer le fichier `*.spec.ts` auprès du composant ou service concerné.
- Utiliser `describe`, `it` et `expect` de Vitest, avec `TestBed` si le test a besoin d'injection Angular.
- Utiliser `HttpTestingController` pour vérifier les appels HTTP sans dépendre d'un serveur réel.
- Tester le comportement observable par l'utilisateur ou le consommateur du service plutôt que ses seuls détails internes.

Lorsqu'un bug est corrigé, ajouter un test de régression si le comportement peut être reproduit de manière fiable et automatisée.

## 9. Résultats, rapports et problèmes courants

La sortie des commandes indique le nombre de tests réussis, échoués et ignorés. Un test ignoré ou non concluant n'est pas un test validé : vérifier s'il dépend d'un prérequis manquant, notamment PostgreSQL.

Pour produire un rapport backend au format TRX :

```powershell
dotnet test backend/ImmoSphere/ImmoSphere.sln --configuration Release --logger trx
```

Les résultats sont générés dans les répertoires de résultats des projets. Ils ne doivent pas être ajoutés au code source par inadvertance. Le dépôt ne fournit pas actuellement de configuration de couverture de code complète avec collecte automatique et seuils ; aucune métrique de couverture n'est donc garantie par le simple succès des tests.

| Problème | Vérification ou solution |
| --- | --- |
| Les tests backend ne démarrent pas | Vérifier le SDK .NET 10, la restauration NuGet et la compilation de la solution. |
| Tests PostgreSQL non concluants | Vérifier que `IMMOSPHERE_TEST_POSTGRES` est définie dans le terminal exécutant les tests. |
| Échec de connexion PostgreSQL local | Vérifier le port `5433`, le conteneur, les droits de création de bases et le mot de passe. |
| Un test d'infrastructure ne se termine pas | Isoler le projet puis la classe concernée ; consulter les logs et vérifier ses dépendances et attentes asynchrones. |
| Tests frontend non détectés ou dépendances manquantes | Vérifier le dossier `frontend/`, `npm ci` et les fichiers `*.spec.ts`. |
| `npm test` reste ouvert après les résultats | Vérifier le mode watch ; utiliser `npm test -- --watch=false` pour une exécution unique. |

Pour diagnostiquer un test backend bloqué, le mécanisme de diagnostic peut être utilisé avec un délai adapté, par exemple :

```powershell
dotnet test backend/ImmoSphere/test/ImmoSphere.Infrastructure.Tests/ImmoSphere.Infrastructure.Tests.csproj --configuration Release --filter "TestCategory!=PostgreSQL" --blame-hang --blame-hang-timeout 2m --blame-hang-dump-type none
```

Ce délai est une aide au diagnostic et non une garantie de durée normale des tests. Il peut interrompre l'hôte de test ; examiner les bases temporaires éventuelles si des tests PostgreSQL ont été exécutés précédemment.

## 10. Tests et intégration continue

La pipeline [`.gitlab-ci.yml`](../.gitlab-ci.yml) comporte actuellement un build backend et frontend, une vérification des migrations EF Core, ainsi que des jobs de publication et de déploiement lorsque le tag est protégé.

Les commandes `dotnet test` et `npm test` ne figurent pas actuellement dans la pipeline. La réussite du build n'est donc pas une validation automatisée de la suite de tests.

Avant une Merge Request, il est recommandé de :

- Exécuter les tests liés à la fonctionnalité et les suites disponibles.
- Ajouter une migration si le modèle EF Core a évolué.
- Vérifier la compilation des composants modifiés.
- Indiquer dans la Merge Request les tests exécutés et les vérifications manuelles réalisées, ainsi que les tests non exécutés et leur raison.

Avant un tag de production, exécuter les suites backend et frontend pertinentes, vérifier les tests d'intégration nécessaires et résoudre les échecs bloquants. Pour automatiser cette validation à l'avenir, il serait possible d'ajouter des jobs de tests et de conservation des rapports avant la phase `publish`, sans modifier le fonctionnement documenté de la pipeline actuelle.

[Retour au README principal](../README.md)
