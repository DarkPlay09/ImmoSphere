# Déploiement d'ImmoSphere

Ce document présente la procédure de livraison d'une version d'ImmoSphere, de la validation du code jusqu'à sa publication sur le serveur de production.

La configuration de référence versionnée se trouve dans [`.gitlab-ci.yml`](../.gitlab-ci.yml). Le déploiement effectif est délégué à un script installé sur le VPS : son contenu, les fichiers Compose de production et la configuration du proxy du serveur ne figurent pas dans ce dépôt. Les étapes relatives à ces éléments sont donc des points de contrôle, et non une description vérifiée de leur implémentation.

**Adresse déclarée de l'environnement de production :** <https://immosphereb3.cloud>

## 1. Architecture de déploiement

ImmoSphere est livré sous la forme de deux images Docker distinctes :

| Composant | Image de base à l'exécution | Port interne | Rôle |
| --- | --- | --- | --- |
| Frontend | `nginx:stable-alpine` | `80` | Distribuer l'application Angular compilée. |
| Backend | `mcr.microsoft.com/dotnet/aspnet:10.0` | `8080` | Exécuter l'API ASP.NET Core en environnement `Production`. |
| Base de données | PostgreSQL 17 (version utilisée dans le projet) | `5432` par défaut | Assurer la persistance des données métier. |

```mermaid
flowchart LR
    G["Dépôt GitLab"] -->|"Tag de version protégé"| C["Pipeline GitLab"]
    C -->|"Construction et publication"| R["Registre Docker GitLab"]
    C -->|"SSH · script de déploiement"| V["VPS"]
    R -->|"Images versionnées"| V
    U["Navigateur"] <-->|"HTTPS"| V
```

L'organisation technique des composants est détaillée dans [ARCHITECTURE.md](ARCHITECTURE.md). Le Compose `backend/ImmoSphere/compose.yaml` appartient à l'environnement de développement : il lance PostgreSQL et Mailpit, mais ne constitue pas un fichier de déploiement complet de production.

## 2. Déclenchement de la pipeline GitLab

Le runner utilisé est identifié par le tag `immosphere-ci`.

| Événement | Build | Publication des images | Déploiement |
| --- | --- | --- | --- |
| Merge Request | Oui | Non | Non |
| Pipeline sur `main` | Oui | Non | Non |
| Tag protégé au format `vX.Y.Z` | Oui | Oui | Oui |
| Tag non protégé au format `vX.Y.Z` | Oui | Non | Non |
| Branche de travail sans Merge Request | Non | Non | Non |
| Tag ne respectant pas le format | Non | Non | Non |

Ces règles proviennent de `workflow.rules` et des règles des jobs `publish` et `deploy`. La publication et le déploiement sont automatiques pour les tags correspondant à l'expression `^v[0-9]+\.[0-9]+\.[0-9]+$`, à condition qu'il s'agisse d'une référence protégée.

Un merge dans `main` ne déploie donc pas directement l'application. La production est mise à jour lors de la publication d'un tag de version protégé. La pipeline actuelle ne vérifie toutefois pas que le commit ciblé par le tag appartient à `main` : l'équipe doit s'en assurer lors de la création du tag et contrôler les droits de création des tags protégés dans GitLab.

## 3. Étapes de la pipeline

```mermaid
flowchart TD
    A["Build backend · .NET 10"] --> C["Publication backend"]
    B["Build frontend · Node.js 24"] --> D["Publication frontend"]
    C --> E["Déploiement production"]
    D --> E
```

### Build

| Job | Opérations |
| --- | --- |
| `build-backend` | Restauration NuGet, compilation Release de `ImmoSphere.sln`, installation de `dotnet-ef` 10.0.0 et vérification `migrations has-pending-model-changes`. |
| `build-frontend` | Installation des dépendances verrouillées avec `npm ci`, puis compilation Angular en configuration de production. |

La vérification EF Core sert à détecter les modifications du modèle qui n'ont pas fait l'objet d'une migration versionnée. Elle n'applique aucune migration à la base de production.

> Une pipeline `build` réussie confirme la compilation et les contrôles configurés, mais pas la réussite des tests : la pipeline actuelle ne lance ni `dotnet test` ni `npm test`. Voir [TESTING.md](TESTING.md) pour les vérifications à exécuter avant la livraison.

### Publication

Les jobs `publish-backend` et `publish-frontend` s'appuient sur Docker CLI 29 et Docker-in-Docker rootless. Ils s'authentifient au registre GitLab et construisent les images pour la plateforme `linux/amd64`.

Les images publiées sont nommées :

```text
$CI_REGISTRY_IMAGE/backend:$CI_COMMIT_TAG
$CI_REGISTRY_IMAGE/frontend:$CI_COMMIT_TAG
```

Avant la construction du frontend, la pipeline écrit `frontend/public/version.json` avec le tag de version courant. Ce fichier est inclus dans les ressources statiques du build Angular.

Les Dockerfiles sont versionnés dans [`backend/ImmoSphere/Dockerfile`](../backend/ImmoSphere/Dockerfile) et [`frontend/Dockerfile`](../frontend/Dockerfile). Les secrets de production ne sont pas fournis à ces étapes de compilation.

### Déploiement

Le job `deploy-production` dépend explicitement des deux jobs de publication. Il utilise un groupe de ressources `production` pour éviter l'exécution simultanée de plusieurs jobs de déploiement.

Après configuration de la connexion SSH, il demande au serveur d'exécuter la commande suivante avec la valeur du tag GitLab :

```text
sudo -n /usr/local/sbin/immosphere-deploy '<TAG_DE_VERSION>'
```

Le script distant est responsable de la mise en service des images. Sa logique de récupération des images, de migration, de redémarrage, de validation et de retour arrière doit être vérifiée par un administrateur autorisé du VPS.

## 4. Prérequis pour la mise en production

### GitLab

- Un runner `immosphere-ci` opérationnel, prenant en charge les images de compilation et le service Docker-in-Docker configurés dans la pipeline.
- Un registre Docker accessible par les jobs de publication et le serveur de déploiement.
- Une règle de tags protégés couvrant les versions `vX.Y.Z`, avec des droits de création réservés aux personnes autorisées à publier.
- Les variables GitLab de type fichier `SSH_PRIVATE_KEY` et `SSH_KNOWN_HOSTS`, utilisées par le job SSH. Le contenu de ces fichiers ne doit pas être ajouté au dépôt.

Les variables CI et les autres paramètres sont recensés dans [CONFIGURATION.md](CONFIGURATION.md).

### VPS de production

Avant une livraison, vérifier que les éléments suivants sont disponibles et correctement configurés :

- Docker et la configuration de déploiement de production.
- Le script `immosphere-deploy` et les droits nécessaires à son exécution par le compte de déploiement prévu dans la pipeline.
- La configuration backend, injectée à l'exécution du conteneur, notamment la connexion PostgreSQL, les clés d'authentification, SMTP et les éventuels services externes.
- Le routage HTTPS vers le frontend, les endpoints de l'API et les ressources exposées par le backend. Le frontend de production utilise une URL d'API relative et son Nginx embarqué sert uniquement la SPA.
- La persistance des données PostgreSQL et des fichiers stockés sous `wwwroot/uploads/` du backend (dans l'image, `/app/wwwroot/uploads`). L'utilisateur du conteneur backend étant non-root, ses répertoires d'écriture doivent être accessibles.
- Des sauvegardes exploitables de la base et des fichiers, particulièrement avant les modifications du schéma de données.

Ne pas réutiliser le `.env` local, les clés de développement ou les comptes de démonstration pour la production.

## 5. Publier une nouvelle version

La convention de versionnement des tags est `vMAJEUR.MINEUR.CORRECTIF`, par exemple `v1.2.3`.

### Préparer la livraison

Depuis la racine du dépôt, se placer sur la branche principale à jour :

```powershell
git switch main
git pull --ff-only origin main
git status
```

Avant de créer un tag :

1. Vérifier que les modifications de la version sont fusionnées dans `main` et que la branche locale correspond au commit à livrer.
2. Vérifier le succès de la pipeline de `main` et l'état propre du dépôt.
3. Exécuter les tests backend et frontend, et réaliser les vérifications décrites dans [TESTING.md](TESTING.md).
4. Vérifier les migrations et leur compatibilité avec la version déployée ; prévoir les opérations de sauvegarde et de retour arrière nécessaires.
5. Choisir un numéro de version disponible et obtenir la validation de la livraison par l'équipe.

### Créer et pousser le tag

Exemple pour une version `v1.2.3` (remplacer par la version effectivement retenue) :

```powershell
$version = "v1.2.3"
git tag --list "$version"
git ls-remote --tags origin "refs/tags/$version"
```

Si le tag est déjà présent localement ou sur le dépôt distant, ne pas le recréer ni le déplacer. Choisir un numéro de version disponible.

Uniquement lorsque la livraison est validée :

```powershell
git tag -a "$version" -m "Release $version"
git push origin "$version"
```

**Le push d'un tag de version protégé déclenche le déploiement de production.** Suivre le pipeline correspondant dans GitLab et vérifier que les deux images portent le tag attendu avant de contrôler la mise en service.

## 6. Migrations de production

Le Dockerfile backend génère un bundle de migrations Entity Framework Core autonome pour `linux-x64`, présent à l'emplacement `/app/efbundle` de l'image finale.

L'API n'applique automatiquement les migrations en attente qu'en environnement `Development`. En production, la base doit donc être mise à jour par le processus de déploiement avant le démarrage de la version qui dépend du nouveau schéma.

L'opérateur du serveur doit vérifier que le processus distant prévoit :

1. La sauvegarde des données et la vérification d'une stratégie de retour arrière pour les migrations concernées.
2. L'exécution du bundle de la version à livrer, dans l'environnement du conteneur avec sa chaîne de connexion PostgreSQL réelle (`ConnectionStrings__DefaultConnection`).
3. Le contrôle du code de sortie de la migration et l'arrêt du déploiement en cas d'échec.
4. Le démarrage de l'API et du frontend avec les images de la même version, puis leur validation.

Ces points ne signifient pas que le script distant les réalise déjà : son contenu n'est pas disponible dans le dépôt. La présence d'un bundle dans l'image ne garantit pas son exécution automatique.

Ne pas utiliser les commandes de suppression d'une migration locale pour corriger une migration déjà appliquée en production. Consulter [MIGRATIONS.md](MIGRATIONS.md) pour le fonctionnement d'EF Core dans le projet.

## 7. Vérifications après déploiement

### Depuis GitLab et le serveur

- Les deux jobs de publication et le job de déploiement doivent être réussis pour le tag livré.
- Les conteneurs frontend et backend doivent utiliser les images du tag attendu et être démarrés.
- Vérifier les journaux du backend et les erreurs du service de données.

Exemples de commandes d'inspection sur le VPS (remplacer les noms de conteneurs fictifs par ceux réellement déployés) :

```bash
docker ps -a
docker inspect --format '{{.Config.Image}}' NOM_CONTENEUR_API
docker inspect --format '{{.Config.Image}}' NOM_CONTENEUR_FRONTEND
docker logs --tail 100 NOM_CONTENEUR_API
```

Ces commandes permettent de consulter l'état et les images sans modifier le déploiement. Ne pas partager les journaux s'ils contiennent des données personnelles ou confidentielles.

### Depuis le client web

| Vérification | Résultat attendu |
| --- | --- |
| `https://immosphereb3.cloud/` | Application Angular accessible en HTTPS. |
| `/version.json` | Objet JSON contenant le tag du frontend livré. |
| `/api/accueil/biens` | Réponse JSON 200 contenant les annonces publiques (une liste vide est possible). |
| Navigation vers une page interne et actualisation | La SPA se charge correctement sur les routes Angular. |
| Affichage d'une annonce existante avec médias | Images et panoramas disponibles, selon les données de l'annonce. |
| Connexion avec un compte de test autorisé | Authentification et navigation conformes au mode configuré, sans modifier des données métier réelles. |

Exemple de contrôles HTTP en lecture seule :

```bash
curl -fsS https://immosphereb3.cloud/version.json
curl -fsS https://immosphereb3.cloud/api/accueil/biens
```

Sous Windows, utiliser `curl.exe` si nécessaire. Vérifier la nature JSON de la réponse API : une réponse HTML peut révéler que le proxy a transmis la requête au frontend par erreur. Le fichier `version.json` permet de vérifier le frontend, mais ne suffit pas à confirmer la version de l'API.

Les endpoints `/dev/database-check` et `/openapi/v1.json` sont réservés au mode `Development` dans le code actuel ; ils ne sont pas des critères d'accessibilité en production.

## 8. Retour arrière et gestion des incidents

En cas d'échec après une livraison, relever la version concernée, les logs de la pipeline et les journaux du serveur. Identifier la dernière version connue comme fonctionnelle et vérifier la disponibilité de ses images dans le registre.

Un éventuel retour aux images précédentes doit être effectué selon la procédure autorisée sur le VPS, après vérification de leur compatibilité avec le schéma PostgreSQL présent. Si des migrations ont changé le schéma ou les données, un simple retour d'image peut être insuffisant ; l'opérateur doit établir la procédure de restauration ou de correction adaptée. Ne pas déplacer un tag publié et ne pas supprimer les volumes de production pour effectuer un retour arrière.

Aucune procédure de rollback automatique versionnée n'est fournie dans ce dépôt. Une restauration des données peut entraîner une perte des modifications intervenues depuis la sauvegarde : elle ne doit pas être improvisée.

| Symptôme | Vérifications prioritaires |
| --- | --- |
| Aucun pipeline pour un tag | Format `vX.Y.Z`, présence du tag sur GitLab et règles `workflow`. |
| Build réussi, aucun job de publication | Vérifier si le tag est protégé ; un pipeline sur `main` ne publie pas les images. |
| Échec de la vérification EF Core | Examiner les modifications du modèle et les migrations versionnées. |
| Échec de publication des images | Disponibilité du runner, service Docker et authentification au registre GitLab. |
| Échec du déploiement SSH | Variables de type fichier, hôte connu, accès réseau, droits du compte de déploiement et script distant. |
| API indisponible après mise à jour | Logs, configuration de l'API, accès PostgreSQL et état des migrations. |
| Réponse HTML sur une route `/api` | Routage du proxy vers le conteneur backend. |
| Médias absents après mise à jour | Persistance, chemins, permissions et routage des fichiers du backend. |
| Frontend et backend de versions différentes | Vérifier le tag des images actives et le fichier de version frontend. |

[Retour au README principal](../README.md)
