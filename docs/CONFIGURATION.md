# Configuration d'ImmoSphere

Ce document recense les paramètres de l'application, leurs valeurs par défaut et la manière de les adapter à un environnement de développement ou de production. Pour installer et lancer le projet pour la première fois, consulter [INSTALLATIONS.md](INSTALLATIONS.md).

Les valeurs confidentielles ne figurent pas dans ce document. Les exemples contenant des noms de paramètres ou des valeurs fictives doivent être adaptés à l'environnement concerné.

## 1. Sources de configuration

| Source | Emplacement | Utilisation |
| --- | --- | --- |
| Configuration commune ASP.NET Core | `backend/ImmoSphere/ImmoSphere.Api/appsettings.json` | Paramètres généraux, annonces, journalisation. |
| Configuration de développement | `backend/ImmoSphere/ImmoSphere.Api/appsettings.Development.json` | Surcharges locales, Mailpit et paramètres de développement. |
| Profils de lancement | `backend/ImmoSphere/ImmoSphere.Api/Properties/launchSettings.json` | URL d'écoute et variables lors d'un lancement avec `dotnet run`. |
| User Secrets | Hors du dépôt, associés au projet `ImmoSphere.Api` | Valeurs confidentielles propres au développeur. |
| Docker Compose local | `backend/ImmoSphere/compose.yaml` et `.env` | Services PostgreSQL et Mailpit. |
| Variables d'environnement | Terminal ou configuration du conteneur backend | Surcharges de configuration, notamment en production. |
| Environnements Angular | `frontend/environments/` et `frontend/angular.json` | URL de l'API et mode d'authentification du frontend. |
| Variables GitLab CI/CD | Paramètres GitLab et `.gitlab-ci.yml` | Construction, publication et déploiement des images Docker. |

Pour l'API, les paramètres spécifiques à l'environnement complètent ou remplacent la configuration commune. En `Development`, les User Secrets permettent de surcharger les valeurs versionnées. Les variables de processus permettent également de surcharger la configuration ASP.NET Core.

> Le fichier `.env` du Docker Compose local n'est pas chargé automatiquement comme configuration de l'API lancée hors Docker. Sa variable `POSTGRES_PASSWORD` doit correspondre au mot de passe présent dans la chaîne de connexion de l'API.

### Notation des paramètres .NET

Une même clé peut être exprimée sous plusieurs formes :

| Support | Exemple |
| --- | --- |
| Fichier JSON | `{ "Annonces": { "LimiteParticulier": 5 } }` |
| User Secrets | `Annonces:LimiteParticulier` |
| Variable d'environnement | `Annonces__LimiteParticulier` |

En particulier, les deux-points (`:`) d'une clé ASP.NET Core deviennent deux underscores (`__`) dans une variable d'environnement.

## 2. Environnements et lancement de l'API

| Paramètre | Valeur ou fonctionnement |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Development` pour les profils de lancement locaux et `Production` dans l'image Docker du backend. |
| Profil `http` | `http://localhost:5108` |
| Profil `https` | `https://localhost:7158` et `http://localhost:5108` |
| `ASPNETCORE_HTTP_PORTS` | `8080` dans l'image Docker du backend. |
| `AllowedHosts` | `*` dans la configuration commune versionnée. |

Le profil `http` est celui utilisé dans le guide d'installation. Le mode HTTPS local nécessite un certificat de développement adapté. Les profils de lancement ne constituent pas la configuration du conteneur de production.

La politique CORS de développement est définie dans [`Program.cs`](../backend/ImmoSphere/ImmoSphere.Api/Program.cs) et autorise actuellement l'origine `http://localhost:4200`. Elle n'est pas exposée sous la forme d'une clé `appsettings`.

## 3. Base de données PostgreSQL

| Paramètre | Utilisation |
| --- | --- |
| `POSTGRES_DB` | `immosphere_dev` dans le Compose local. |
| `POSTGRES_USER` | `immosphere` dans le Compose local. |
| `POSTGRES_PASSWORD` | Mot de passe local à définir dans `backend/ImmoSphere/.env` ; aucune valeur n'est fournie ici. |
| `ConnectionStrings:DefaultConnection` | Chaîne de connexion PostgreSQL lue par l'API. |
| `ConnectionStrings__DefaultConnection` | Équivalent en variable d'environnement, également lu directement par la factory EF Core de conception. |

Le conteneur PostgreSQL écoute sur le port interne `5432`, publié sur `127.0.0.1:5433` pour les applications locales. Les données sont conservées dans le volume `postgres_data`.

Exemple de structure de chaîne de connexion locale, avec un mot de passe fictif à remplacer :

```text
Host=127.0.0.1;Port=5433;Database=immosphere_dev;Username=immosphere;Password=<MOT_DE_PASSE_LOCAL>
```

Les valeurs de production dépendent du réseau, de la base et des identifiants configurés sur le serveur. Il ne faut pas supposer que le port ou l'hôte local du Compose de développement y sont identiques.

Pour les migrations lancées avec `dotnet ef`, définir explicitement `ConnectionStrings__DefaultConnection` dans le terminal. La factory [`ApplicationDbContextFactory.cs`](../backend/ImmoSphere/ImmoSphere.Infrastructure/Persistence/ApplicationDbContextFactory.cs) n'utilise pas les User Secrets et possède une chaîne de connexion fictive si cette variable manque. Voir [MIGRATIONS.md](MIGRATIONS.md) et le guide d'installation pour les commandes.

## 4. Authentification et clés de sécurité

| Clé .NET | Variable d'environnement | Rôle et format |
| --- | --- | --- |
| `Jwt:Key` | `Jwt__Key` | Clé de signature JWT ; valeur Base64 qui représente au moins 32 octets. Obligatoire lors du démarrage de l'API. |
| `Jwt:Issuer` | `Jwt__Issuer` | Émetteur des jetons ; `ImmoSphere.Api` en développement. |
| `Jwt:Audience` | `Jwt__Audience` | Audience des jetons ; `ImmoSphere.Angular` en développement. |
| `Auth:SessionCookiesEnabled` | `Auth__SessionCookiesEnabled` | Active l'authentification par cookie de session, avec validation CSRF pour les requêtes concernées. Les profils locaux la définissent à `true`. |
| `EmailConfirmation:HmacKey` | `EmailConfirmation__HmacKey` | Clé HMAC de confirmation de l'adresse e-mail ; Base64 représentant au moins 32 octets. |
| `Auth:PasswordResetPepper` | `Auth__PasswordResetPepper` | Secret utilisé pour le traitement des codes de réinitialisation de mot de passe ; au moins 32 caractères. |

Les clés de confirmation et de réinitialisation sont nécessaires lorsque les services correspondants sont utilisés. L'émetteur et l'audience doivent correspondre à ceux attendus par l'API lors de la validation des jetons.

Des valeurs de développement pour les clés sont actuellement présentes dans `appsettings.Development.json`. Il faut les réserver à cet environnement et les surcharger localement par des clés propres au développeur, puis fournir des clés indépendantes sur le serveur de production. Le guide [INSTALLATIONS.md](INSTALLATIONS.md) explique leur génération et l'écriture dans User Secrets.

Pour éviter une incohérence d'authentification entre les deux applications, le paramètre backend `Auth:SessionCookiesEnabled` doit être aligné sur `authSessionCookiesEnabled` dans la configuration Angular. En production, la configuration Angular versionnée choisit actuellement le mode Bearer JWT (`false`). Les valeurs effectivement injectées dans le backend de production sont gérées sur le serveur.

La durée de validité des JWT est actuellement codée dans `JwtTokenService` (un jour par défaut, trente jours avec l'option de mémorisation). Elle n'est pas paramétrable via `appsettings` dans la version actuelle.

## 5. Envoi des courriels (SMTP)

Le service [`SmtpEmailService`](../backend/ImmoSphere/ImmoSphere.Infrastructure/Services/Email/SmtpEmailService.cs) utilise les paramètres suivants :

| Clé .NET | Variable d'environnement | Valeur de développement / rôle |
| --- | --- | --- |
| `Smtp:Host` | `Smtp__Host` | `localhost` (host Mailpit depuis l'API locale). |
| `Smtp:Port` | `Smtp__Port` | `1025` |
| `Smtp:EnableSsl` | `Smtp__EnableSsl` | `false` en local ; le service utilise STARTTLS lorsque le paramètre est activé. |
| `Smtp:Username` | `Smtp__Username` | Identifiant du serveur SMTP, non nécessaire pour Mailpit local. |
| `Smtp:Password` | `Smtp__Password` | Mot de passe SMTP ; à conserver hors du dépôt. |
| `Smtp:From` | `Smtp__From` | Adresse de l'expéditeur ; repli sur `noreply@immosphere.local` si absente. |
| `Smtp:FromName` | `Smtp__FromName` | Nom de l'expéditeur ; repli sur `ImmoSphere` si absent. |

Le nom d'utilisateur et le mot de passe SMTP doivent être soit tous les deux renseignés, soit tous les deux absents. Mailpit permet de consulter les messages interceptés à l'adresse <http://localhost:8025> sans envoyer de courriels réels.

En production, renseigner l'hôte, le port, le mode de chiffrement, l'adresse d'expédition et, si nécessaire, les identifiants correspondant au fournisseur SMTP utilisé. La configuration réelle de ce fournisseur n'est pas présente dans le dépôt.

## 6. Services externes

### Cloudinary — retouche de photos par IA

| Clé .NET | Variable d'environnement | Rôle |
| --- | --- | --- |
| `Cloudinary:CloudName` | `Cloudinary__CloudName` | Identifiant du cloud Cloudinary. |
| `Cloudinary:ApiKey` | `Cloudinary__ApiKey` | Clé d'accès à l'API. |
| `Cloudinary:ApiSecret` | `Cloudinary__ApiSecret` | Secret d'accès à l'API. |
| `Cloudinary:EditModel` | `Cloudinary__EditModel` | Modèle d'édition d'image ; `flux-2-flash-edit` par défaut dans `CloudinaryOptions`. |

Les trois identifiants sont nécessaires pour utiliser la retouche d'images. Ils ne sont pas requis pour démarrer l'API ou utiliser les fonctionnalités qui ne font pas appel à Cloudinary. Les identifiants Cloudinary sont configurés côté backend, jamais dans les fichiers Angular.

### Autres intégrations

| Service | Fonctionnalité | Configuration actuelle |
| --- | --- | --- |
| BeSt Address | Recherche et géocodage d'adresses belges | URL du client HTTP définie dans `DependencyInjection.cs`. |
| IBPT | Couverture internet des biens | URL du service définie dans `DependencyInjection.cs`. |
| Busibee | Vérification de données d'entreprises | URL du client HTTP définie dans `Program.cs`. |
| Banque centrale européenne | Taux hypothécaires de référence | URL du client HTTP définie dans `DependencyInjection.cs`. |

Ces intégrations ne disposent pas actuellement de clés `appsettings` permettant de modifier leurs adresses de base. Les adresses sont donc modifiables dans le code des enregistrements HTTP, et une connexion aux services concernés est nécessaire pour les utiliser.

## 7. Annonces, quotas et médias

Les paramètres sont regroupés sous la section `Annonces`. Les valeurs ci-dessous proviennent de `appsettings.json`, du fichier de développement et des valeurs de repli de [`ConfigurationAnnonces.cs`](../backend/ImmoSphere/ImmoSphere.Domain/Core/Bien/ConfigurationAnnonces.cs).

### Quotas d'annonces

| Paramètre sous `Annonces` | Valeur commune | Surcharge de développement | Description |
| --- | --- | --- | --- |
| `LimiteParticulier` | 2 | 100 | Quota sans abonnement actif pour un propriétaire particulier. |
| `LimiteAgenceParDefaut` | 2 | — | Quota sans abonnement actif pour une agence (partagé par ses membres). |
| `PlafondAnnoncesPremium` | `null` | — | Nombre maximal d'annonces pour Premium ; `null` correspond à une formule sans plafond. |
| `LimitesParAbonnement` | `{}` | — | Dictionnaire permettant de définir une limite spécifique pour un nom de formule d'abonnement. |

Une limite spécifique par formule prend le pas sur le plafond Premium général. Les limites numériques utilisées par la règle métier sont ramenées à au moins une annonce. Pour conserver le plafond Premium illimité, laisser le paramètre absent ou nul et ne pas définir de limite spécifique pour cette formule.

Exemple de surcharge locale d'un quota, à titre illustratif :

```powershell
dotnet user-secrets set "Annonces:LimiteParticulier" "10" --project backend/ImmoSphere/ImmoSphere.Api
```

La variable d'environnement équivalente est `Annonces__LimiteParticulier`. Une règle par formule peut notamment être définie avec `Annonces__LimitesParAbonnement__Premium`.

### Limites de nombre et de taille

| Paramètre sous `Annonces` | Valeur commune | Description |
| --- | --- | --- |
| `NombrePhotosMaximum` | 20 | Nombre maximal de photos. |
| `TaillePhotoMaximumOctets` | 10 485 760 (10 Mio) | Taille maximale d'une photo. |
| `NombreVues360Maximum` | 20 | Nombre maximal de panoramas à 360°. |
| `TailleVue360MaximumOctets` | 31 457 280 (30 Mio) | Taille maximale d'un panorama. |
| `TaillePebMaximumOctets` | 10 485 760 (10 Mio) | Taille maximale du certificat PEB. |
| `NombreDocumentsAdditionnelsMaximum` | 20 | Nombre maximal de documents additionnels. |
| `TailleDocumentAdditionnelMaximumOctets` | 10 485 760 (10 Mio) | Taille maximale d'un document additionnel. |

Ces tailles sont exprimées en octets dans la configuration. Les modifier côté backend ne met pas automatiquement à jour d'éventuelles limites du frontend, du serveur HTTP ou du proxy de production : vérifier leur cohérence en cas de changement.

### Répertoires de stockage

Les chemins sont relatifs au répertoire web du backend (`wwwroot`).

| Paramètre sous `Annonces` | Valeur par défaut |
| --- | --- |
| `RepertoirePhotos` | `uploads/biens` |
| `RepertoireVues360` | `uploads/biens-360` |
| `RepertoirePeb` | `uploads/peb` |
| `RepertoireDocumentsAdditionnels` | `uploads/documents-biens` |

Le dossier `wwwroot/uploads/` est ignoré par Git. Ces fichiers doivent être conservés séparément du code source. Le déploiement doit prévoir leur persistance entre les remplacements de conteneurs. Modifier les répertoires nécessite également de tenir compte des références existantes dans la base de données et de la configuration de diffusion des fichiers.

## 8. Données de démonstration et paiement

| Clé .NET | Variable d'environnement | Comportement |
| --- | --- | --- |
| `Seed:DemoUsers` | `Seed__DemoUsers` | `false` par défaut ; autorise la création des comptes de démonstration. |
| `DemoSeed:Password` | `DemoSeed__Password` | Mot de passe des comptes de démonstration, exigé si `Seed:DemoUsers` est activé. |
| `Seed:DemoData` | `Seed__DemoData` | Permet de demander les données de démonstration hors `Development`. En `Development`, la demande de seed est automatique, mais les données ne sont chargées que si les comptes de démonstration sont activés. |
| `Paiement:Simulation:Active` | `Paiement__Simulation__Active` | `true` en développement ; `false` par défaut. Autorise le refus de paiement simulé demandé par le client. |

Les rôles et certaines données de référence sont initialisés indépendamment des comptes de démonstration. Pour charger un environnement de démonstration local, suivre les instructions de [INSTALLATIONS.md](INSTALLATIONS.md). En production, conserver les comptes et les données de démonstration désactivés, sauf environnement spécifiquement prévu à cet effet.

**Attention :** `Paiement:Simulation:Active=false` ne bascule pas vers un système de paiement réel. Le conteneur de dépendances enregistre toujours `PasserelleDePaiementSimulee`, qui confirme les paiements sauf en cas de refus simulé autorisé. Il n'existe donc pas de clé Stripe à configurer dans cette implémentation.

## 9. Journalisation

Le backend utilise Serilog, configuré dans la section `Serilog` de `appsettings.json`.

| Paramètre | Valeur commune |
| --- | --- |
| `Serilog:MinimumLevel:Default` | `Information` |
| `Serilog:MinimumLevel:Override:Microsoft` | `Warning` |
| `Serilog:MinimumLevel:Override:System` | `Warning` |
| Destinations des logs | Console et fichier `Logs/immosphere-.log` |
| Rotation des fichiers | Quotidienne et lorsque la limite de taille est atteinte |
| Limite de taille du fichier | 10 485 760 octets (10 Mio) |
| Nombre de fichiers conservés | 7 |

Le dossier `Logs/` et les fichiers `*.log` sont ignorés par Git. Il est notamment possible de surcharger le niveau de journalisation avec `Serilog__MinimumLevel__Default`.

## 10. Configuration Angular

L'environnement est sélectionné à la compilation grâce aux remplacements de fichiers définis dans [`angular.json`](../frontend/angular.json). Les paramètres sont accessibles côté navigateur : ils ne doivent contenir aucun mot de passe ni clé privée.

| Configuration | Fichier utilisé | `apiUrl` | `authSessionCookiesEnabled` |
| --- | --- | --- | --- |
| Développement | `environments.development.ts` | `http://localhost:5108` | `true` |
| Mobile (HTTP ou HTTPS) | `environments.mobile.ts` | Chaîne vide (origine courante, proxy local) | `true` |
| Production | `environments.production.ts` | Chaîne vide (origine courante) | `false` |

`environments.ts` constitue le fichier importé par les services frontend ; il est remplacé selon la configuration de build. `npm start` utilise la configuration de développement, tandis que `npm run build -- --configuration production` construit le frontend destiné au déploiement.

### Développement sur mobile

Depuis `frontend/` :

```powershell
npm run mobile
```

Cette configuration écoute sur `0.0.0.0` pour permettre l'accès depuis un appareil du réseau local. Le proxy [`proxy.mobile.json`](../frontend/proxy.mobile.json) transmet les requêtes `/api` et `/images` à `http://localhost:5108`. Les autres chemins de ressources ne sont pas déclarés dans ce proxy.

Une variante HTTPS est également disponible via `npm run mobile:https`. Elle nécessite les fichiers `frontend/certificates/immosphere-mobile.pem` et `frontend/certificates/immosphere-mobile-key.pem`, qui doivent être fournis localement ; le répertoire est ignoré par Git.

## 11. Configuration de production et CI/CD

### Backend de production

L'image Docker du backend définit `ASPNETCORE_ENVIRONMENT=Production` et `ASPNETCORE_HTTP_PORTS=8080`. La configuration complète du serveur de production n'est pas versionnée dans ce dépôt. Les valeurs sont à fournir au processus backend ou au conteneur concerné, avec les clés listées précédemment.

Paramètres principaux à vérifier avant un déploiement :

- Chaîne de connexion PostgreSQL et présence des migrations nécessaires.
- Clé JWT, émetteur, audience, clé HMAC de confirmation et secret de réinitialisation indépendants du développement.
- Mode d'authentification aligné avec la configuration du frontend.
- Paramètres et identifiants SMTP adaptés à l'environnement.
- Identifiants Cloudinary si la retouche IA doit être disponible.
- Quotas d'annonces, limites des médias, stockage persistant et accès aux fichiers.
- Comptes et données de démonstration désactivés dans l'environnement de production ordinaire.
- Routage HTTPS des pages Angular, de l'API et des ressources du backend.

Cette liste décrit les paramètres du code ; elle ne fournit pas les valeurs réelles ni la configuration des conteneurs hébergés sur le VPS.

### Variables du pipeline GitLab

La pipeline [`.gitlab-ci.yml`](../.gitlab-ci.yml) utilise notamment les variables suivantes :

| Variable | Provenance / utilisation |
| --- | --- |
| `CI_REGISTRY`, `CI_REGISTRY_IMAGE` | Registre et chemin des images Docker fournis par GitLab. |
| `CI_REGISTRY_USER`, `CI_REGISTRY_PASSWORD` | Identifiants automatiques de publication dans le registre. |
| `CI_PIPELINE_SOURCE`, `CI_COMMIT_BRANCH`, `CI_COMMIT_TAG`, `CI_COMMIT_REF_PROTECTED` | Métadonnées GitLab utilisées par les règles de déclenchement de la pipeline. |
| `SSH_PRIVATE_KEY` | Variable GitLab de type fichier, contenant la clé privée utilisée par le job de déploiement. |
| `SSH_KNOWN_HOSTS` | Variable GitLab de type fichier, contenant les hôtes SSH de confiance utilisés par le job de déploiement. |

La publication et le déploiement sont définis pour les tags de version protégés au format `vX.Y.Z`. Les variables SSH doivent être configurées dans GitLab et accessibles uniquement aux jobs autorisés ; ne pas recopier leur contenu dans le dépôt.

## 12. Configuration des tests

La variable d'environnement `IMMOSPHERE_TEST_POSTGRES` permet d'exécuter les tests d'infrastructure nécessitant un véritable serveur PostgreSQL. Sans cette variable, les tests qui l'exigent sont déclarés non concluants ou ignorés. Les tests concernés utilisent une base dédiée temporaire : ne jamais leur transmettre de connexion de production.

[Retour au README principal](../README.md)
