# Installation et lancement en local

Ce guide permet de récupérer ImmoSphere, de configurer son environnement de développement et de démarrer l'application sur un poste local.

Le frontend Angular et le backend ASP.NET Core sont lancés séparément. Docker Compose fournit les deux services nécessaires au développement : PostgreSQL et Mailpit.

Les commandes ci-dessous sont prévues pour PowerShell. Sauf indication contraire, elles sont exécutées depuis la racine du dépôt `immosphere/`.

## 1. Prérequis

| Outil | Version recommandée | Utilisation |
| --- | --- | --- |
| Git | Une version récente | Récupération du projet |
| SDK .NET | 10.0 | Restauration, compilation et exécution du backend |
| Node.js | 24 | Exécution des outils Angular, comme dans la CI |
| npm | Version fournie avec Node.js 24 | Installation des dépendances du frontend |
| Docker | Avec Docker Compose (`docker compose`) | PostgreSQL 17 et Mailpit |

Sur Windows, Docker Desktop doit être démarré et configuré pour utiliser les conteneurs Linux. Angular CLI est installé avec les dépendances npm du projet : il n'est pas nécessaire de l'installer globalement.

Vérifier que les outils sont accessibles :

```powershell
git --version
dotnet --version
node --version
npm --version
docker version
docker compose version
```

## 2. Récupérer le projet

```powershell
git clone https://git.helmo.be/students/info/q240075/immosphere.git
cd immosphere
```

Un compte disposant des droits d'accès au dépôt GitLab est nécessaire. Si le projet est déjà cloné, se placer simplement dans sa racine.

## 3. Démarrer PostgreSQL et Mailpit

Le fichier Compose se trouve dans `backend/ImmoSphere/compose.yaml`.

Créer le fichier `backend/ImmoSphere/.env` s'il n'existe pas encore, avec le contenu suivant :

```dotenv
POSTGRES_PASSWORD=REMPLACER_PAR_UN_MOT_DE_PASSE_LOCAL
```

Remplacer la valeur par un mot de passe unique réservé à l'environnement local. Pour simplifier la configuration ci-dessous, utiliser une valeur longue composée de lettres et de chiffres. Si le fichier existe déjà, conserver sa valeur.

> Le fichier `.env` est ignoré par Git. Ne jamais le commiter ni réutiliser les identifiants de production. Si le volume PostgreSQL existe déjà, modifier le mot de passe dans `.env` ne modifie pas celui de l'utilisateur PostgreSQL déjà créé.

Depuis la racine du dépôt :

```powershell
cd backend/ImmoSphere
docker compose up -d
docker compose ps
docker compose exec postgres pg_isready -U immosphere -d immosphere_dev
cd ../..
```

| Service | Adresse locale |
| --- | --- |
| PostgreSQL | `127.0.0.1:5433` |
| Mailpit (SMTP) | `localhost:1025` |
| Mailpit (interface web) | <http://localhost:8025> |

PostgreSQL utilise la base `immosphere_dev` et l'utilisateur `immosphere`. Le port local est `5433`, et non le port PostgreSQL habituel `5432`.

## 4. Configurer le backend

L'API utilise la configuration ASP.NET Core et le système **User Secrets** pour les valeurs propres à chaque développeur. Le projet API possède déjà un identifiant User Secrets ; il est inutile de le réinitialiser.

Depuis la racine du dépôt, saisir le même mot de passe que dans le fichier `.env` :

```powershell
$api = "backend/ImmoSphere/ImmoSphere.Api"
$postgresPassword = Read-Host "Mot de passe PostgreSQL defini dans .env"
$connectionString = "Host=127.0.0.1;Port=5433;Database=immosphere_dev;Username=immosphere;Password=$postgresPassword"

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "$connectionString" --project $api
```

### Clés de sécurité locales

Les paramètres de développement existent déjà dans `appsettings.Development.json`. Il est recommandé de remplacer les clés de développement partagées par des valeurs uniques, avec User Secrets. Exécuter ces commandes une seule fois lors de la configuration d'un nouvel environnement :

```powershell
function New-LocalKey {
    $bytes = New-Object byte[] 32
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    [Convert]::ToBase64String($bytes)
}

dotnet user-secrets set "Jwt:Key" (New-LocalKey) --project $api
dotnet user-secrets set "EmailConfirmation:HmacKey" (New-LocalKey) --project $api
dotnet user-secrets set "Auth:PasswordResetPepper" (New-LocalKey) --project $api
```

Ne pas régénérer ces clés à chaque démarrage : cela peut invalider les sessions et codes déjà émis. Elles restent locales au poste et ne sont pas enregistrées dans le dépôt.

### Services externes (facultatif)

Mailpit remplace l'envoi réel de courriels en développement : la configuration SMTP locale utilise `localhost:1025` par défaut, sans TLS. Les e-mails d'inscription et de réinitialisation peuvent être consultés depuis son interface web.

La retouche de photos par IA nécessite un compte Cloudinary et des identifiants valides. Elle n'est pas nécessaire au démarrage de l'application. Pour utiliser cette fonctionnalité, remplacer les valeurs ci-dessous par les identifiants du compte de développement :

```powershell
dotnet user-secrets set "Cloudinary:CloudName" "NOM_DU_CLOUD" --project $api
dotnet user-secrets set "Cloudinary:ApiKey" "CLE_API" --project $api
dotnet user-secrets set "Cloudinary:ApiSecret" "SECRET_API" --project $api
```

Certaines fonctionnalités, notamment la recherche d'adresses et la vérification de la couverture internet, utilisent des services externes et nécessitent une connexion internet. Le paiement utilise actuellement la passerelle simulée du backend en développement ; aucun identifiant Stripe n'est nécessaire pour lancer le projet.

## 5. Restaurer et lancer le backend

```powershell
dotnet restore backend/ImmoSphere/ImmoSphere.sln
dotnet build backend/ImmoSphere/ImmoSphere.sln --no-restore
dotnet run --project backend/ImmoSphere/ImmoSphere.Api --launch-profile http --no-build
```

Le profil `http` démarre l'API sur <http://localhost:5108> en environnement `Development`.

Au démarrage, l'API applique automatiquement les migrations EF Core en attente dans cet environnement et initialise les rôles et certaines données de référence. Laisser le terminal ouvert pendant l'utilisation de l'application.

### Appliquer les migrations manuellement (facultatif)

L'outil `dotnet-ef` est nécessaire uniquement pour les opérations manuelles de migration. Son installation et les commandes détaillées sont présentées dans [MIGRATIONS.md](MIGRATIONS.md).

Pour une application manuelle des migrations, arrêter l'API si elle tourne et définir également la chaîne de connexion dans le terminal. En effet, la factory EF Core de conception lit directement la variable d'environnement et non les User Secrets :

```powershell
$env:ConnectionStrings__DefaultConnection = $connectionString
dotnet ef database update --project backend/ImmoSphere/ImmoSphere.Infrastructure --startup-project backend/ImmoSphere/ImmoSphere.Api
Remove-Item Env:ConnectionStrings__DefaultConnection
```

Ces commandes supposent que `$connectionString` a été définie à l'étape 4 dans le même terminal, que PostgreSQL est démarré et que `dotnet-ef` est installé.

### Activer les comptes et données de démonstration (facultatif)

Sans configuration supplémentaire, les comptes de démonstration ne sont pas créés et les données de démonstration ne sont pas chargées. Pour découvrir le site avec des annonces et comptes préremplis, arrêter l'API et exécuter depuis la racine du dépôt :

```powershell
$api = "backend/ImmoSphere/ImmoSphere.Api"
$demoPassword = Read-Host "Mot de passe des comptes de demonstration"
dotnet user-secrets set "DemoSeed:Password" "$demoPassword" --project $api
dotnet user-secrets set "Seed:DemoUsers" "true" --project $api
```

Choisir un mot de passe d'au moins huit caractères, contenant une majuscule, une minuscule et un chiffre. Au prochain démarrage en `Development`, le backend initialise les comptes et les données de démonstration. Les adresses des comptes sont définies dans [`IdentitySeeder.cs`](../backend/ImmoSphere/ImmoSphere.Infrastructure/Persistence/Seeders/IdentitySeeder.cs).

Ces comptes doivent être réservés à une base de développement. Désactiver `Seed:DemoUsers` ne supprime pas les comptes déjà créés, et changer le mot de passe de seed ne réinitialise pas automatiquement leurs mots de passe.

## 6. Installer et lancer le frontend

Dans un deuxième terminal, depuis la racine du dépôt :

```powershell
cd frontend
npm ci
npm start
```

`npm ci` utilise les versions verrouillées dans `package-lock.json`. Le serveur Angular démarre sur <http://localhost:4200> et recharge l'application après les modifications du code frontend.

La configuration Angular de développement pointe vers `http://localhost:5108`. Utiliser les adresses `localhost` indiquées, car la politique CORS de l'API autorise précisément l'origine `http://localhost:4200`.

## 7. Vérifier le fonctionnement

| Élément | Vérification |
| --- | --- |
| Frontend | Ouvrir <http://localhost:4200> et vérifier que l'application s'affiche. |
| Backend | Ouvrir <http://localhost:5108/openapi/v1.json> pour consulter la description OpenAPI. |
| Base de données | Ouvrir <http://localhost:5108/dev/database-check> ; la réponse doit confirmer la connexion PostgreSQL. |
| Courriels | Effectuer une inscription ou une réinitialisation et consulter <http://localhost:8025>. |

Les endpoints OpenAPI et de contrôle de la base sont disponibles uniquement en environnement `Development`.

## 8. Arrêter et redémarrer l'environnement

Arrêter Angular et ASP.NET Core avec `Ctrl+C` dans leurs terminaux respectifs, puis arrêter les services Docker :

```powershell
cd backend/ImmoSphere
docker compose stop
```

Pour reprendre le développement, relancer `docker compose up -d`, puis les deux applications. Il n'est pas nécessaire de réinstaller les dépendances ni de reconfigurer les secrets à chaque démarrage. Après une modification des dépendances, relancer `dotnet restore` ou `npm ci` selon le composant concerné.

Le volume PostgreSQL conserve les données entre les arrêts. Ne pas utiliser `docker compose down -v` sauf si une réinitialisation complète et la perte des données locales sont réellement souhaitées.

## 9. Résoudre les problèmes courants

| Problème | Vérification ou solution |
| --- | --- |
| Docker ne répond pas | Démarrer Docker Desktop et vérifier que son moteur Linux est actif. |
| Connexion PostgreSQL refusée | Vérifier les conteneurs, le port `5433` et le mot de passe de la base. |
| Erreur de migration vers le port `1` | Définir `ConnectionStrings__DefaultConnection` comme indiqué à l'étape 5 avant d'utiliser `dotnet ef`. |
| `Clé JWT manquante` ou `Clé JWT trop courte` | Vérifier `Jwt:Key` ; la valeur doit être une clé Base64 représentant au moins 32 octets. |
| Aucun bien de démonstration | Activer `Seed:DemoUsers`, définir `DemoSeed:Password`, puis redémarrer l'API en `Development`. |
| Erreur de communication entre Angular et l'API | Vérifier que les deux processus tournent et que les URL et ports sont ceux documentés. |
| Aucun e-mail reçu | Vérifier que Mailpit tourne et qu'aucune configuration SMTP locale ne remplace celle de développement. |

[Retour au README principal](../README.md)
