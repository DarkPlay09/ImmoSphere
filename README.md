<h1 align="center">
  <img src="frontend/public/logo/logo-immosphere.png" alt="ImmoSphere" width="460" />
</h1>

<p align="center">
  <strong>Découvrez l'immobilier autrement, grâce aux visites virtuelles à 360°.</strong>
</p>

<p align="center">
  Projet intégrateur · HELMo · Bachelier en informatique, orientation développement d'applications (UE44)
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Angular-21-DD0031?style=flat-square&amp;logo=angular&amp;logoColor=white" alt="Angular 21" />
  <img src="https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&amp;logo=dotnet&amp;logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/PostgreSQL-17-4169E1?style=flat-square&amp;logo=postgresql&amp;logoColor=white" alt="PostgreSQL 17" />
  <img src="https://img.shields.io/badge/Docker-2496ED?style=flat-square&amp;logo=docker&amp;logoColor=white" alt="Docker" />
  <a href="https://git.helmo.be/students/info/q240075/immosphere/-/pipelines"><img src="https://git.helmo.be/students/info/q240075/immosphere/badges/main/pipeline.svg" alt="Statut de la pipeline GitLab" /></a>
</p>

<p align="center">
  <a href="https://immosphereb3.cloud"><strong>Accéder à l'application</strong></a>
  &nbsp;·&nbsp;
  <a href="docs/INSTALLATIONS.md">Installation</a>
  &nbsp;·&nbsp;
  <a href="#documentation">Documentation</a>
</p>

---

## Présentation

**ImmoSphere** est une plateforme web immobilière destinée au marché belge. Elle a été conçue pour faciliter la recherche, la découverte, la publication et la gestion de biens immobiliers, tout en rapprochant les particuliers, les agents immobiliers et les notaires.

L'application propose une expérience de recherche enrichie, associant des annonces détaillées, une carte interactive et des visites virtuelles immersives à 360°. Elle permet également aux professionnels de gérer leurs annonces, leurs rendez-vous et leurs relations avec les utilisateurs depuis des espaces adaptés à leur rôle.

Développé dans le cadre du projet de l'UE44 à HELMo, ImmoSphere met en pratique les compétences de l'équipe en analyse, conception, développement full-stack, tests et déploiement d'une application web.

## Fonctionnalités principales

### Rechercher et découvrir un bien

- Recherche d'annonces de vente ou de location avec filtres multicritères.
- Exploration des biens sur une carte interactive.
- Consultation des caractéristiques, photos, informations PEB et documents disponibles.
- Visites virtuelles à 360° avec navigation immersive.
- Consultation des informations de couverture internet et simulation d'acquisition immobilière.
- Gestion des favoris, historique de consultation et prise de rendez-vous.

### Publier et gérer des annonces

- Parcours de publication guidé, de la création du brouillon à la mise en ligne.
- Recherche et confirmation des adresses belges, gestion des caractéristiques et informations énergétiques.
- Ajout et organisation des photos, panoramas à 360° et documents associés.
- Gestion des annonces, de leur état commercial et des disponibilités de visite.
- Abonnements et fonctionnalités Premium, dont la retouche d'images par IA.

### Accompagner les professionnels

- Annuaires des agences immobilières et des notaires.
- Espaces de gestion d'agence pour le suivi des annonces, de l'équipe et des rendez-vous.
- Espace notarial pour les demandes d'association, les clients et les dossiers.
- Système d'avis et outils de gestion et de modération pour les administrateurs.

L'interface est disponible en français, néerlandais, allemand et anglais. Les fonctionnalités sont adaptées aux différents rôles de l'application, avec un accès aux espaces protégés après authentification.

> ImmoSphere est un projet académique. La passerelle de paiement est actuellement simulée ; elle ne réalise pas de transactions financières réelles.

## Technologies

| Domaine | Technologies |
| --- | --- |
| Frontend | Angular 21, TypeScript, RxJS, SCSS |
| Backend | ASP.NET Core 10, C# |
| Base de données | PostgreSQL 17, Entity Framework Core, Npgsql |
| Cartographie et immersion | Leaflet, Photo Sphere Viewer |
| Authentification | ASP.NET Core Identity, JWT |
| Internationalisation | ngx-translate |
| Tests | MSTest, Vitest |
| Infrastructure | Docker, Nginx, GitLab CI/CD |

## Architecture

ImmoSphere repose sur une architecture **N-Tier à trois tiers**, séparant la présentation, la logique applicative et la persistance des données.

```mermaid
flowchart LR
    F["Frontend · Angular"] <-->|"API REST"| B["Backend · ASP.NET Core"]
    B <-->|"Entity Framework Core"| D[("PostgreSQL")]
```

Le backend est structuré en trois projets .NET : `ImmoSphere.Api`, `ImmoSphere.Domain` et `ImmoSphere.Infrastructure`. Le frontend et le backend sont compilés et déployés séparément dans des conteneurs Docker.

Consulter [ARCHITECTURE.md](docs/ARCHITECTURE.md) pour les responsabilités, les dépendances, les diagrammes détaillés et l'organisation du dépôt.

## Démarrage rapide

### Prérequis

- Git
- SDK .NET 10
- Node.js 24 et npm
- Docker avec Docker Compose

### Cloner le projet

```bash
git clone https://git.helmo.be/students/info/q240075/immosphere.git
cd immosphere
```

Suivre le [guide d'installation](docs/INSTALLATIONS.md) pour configurer PostgreSQL, Mailpit et les secrets locaux de l'API avant de démarrer le projet.

| Service | Adresse en développement |
| --- | --- |
| Application Angular | <http://localhost:4200> |
| API ASP.NET Core | <http://localhost:5108> |
| PostgreSQL | `127.0.0.1:5433` |
| Mailpit | <http://localhost:8025> |

## Documentation

| Document | Contenu |
| --- | --- |
| [INSTALLATIONS.md](docs/INSTALLATIONS.md) | Prérequis, installation et lancement en local. |
| [ARCHITECTURE.md](docs/ARCHITECTURE.md) | Architecture logicielle et organisation des composants. |
| [CONFIGURATION.md](docs/CONFIGURATION.md) | Paramètres, variables d'environnement et services externes. |
| [DEPLOYMENT.md](docs/DEPLOYMENT.md) | Docker, pipeline GitLab CI/CD et livraison en production. |
| [TESTING.md](docs/TESTING.md) | Tests automatisés et vérifications fonctionnelles. |
| [MIGRATIONS.md](docs/MIGRATIONS.md) | Gestion des migrations Entity Framework Core. |
| [GIT-WORKFLOW.md](docs/GIT-WORKFLOW.md) | Conventions Git, branches, commits et Merge Requests. |

## Équipe

Projet réalisé par quatre étudiants du bachelier en informatique, orientation développement d'applications, à HELMo :

- Loick Carlier
- Tibo Maes
- Théo Sparmont
- Abdelmajid Yahya
