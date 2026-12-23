# Migrations de la base de données

Les migrations Entity Framework Core sont stockées dans
`backend/ImmoSphere/ImmoSphere.Infrastructure/Persistence/Migrations`.

Les commandes suivantes doivent être exécutées depuis la racine du dépôt. Le projet
`ImmoSphere.Infrastructure` contient le `ApplicationDbContext` et le projet
`ImmoSphere.Api` fournit la configuration nécessaire à son démarrage.

## Installer l'outil Entity Framework Core

```powershell
dotnet tool install --global dotnet-ef --version "10.*"
```

Si l'outil est déjà installé, il peut être mis à jour avec :

```powershell
dotnet tool update --global dotnet-ef --version "10.*"
```

## Créer une migration

Remplacer `NomDeLaMigration` par un nom précis décrivant la modification du modèle.

```powershell
dotnet ef migrations add NomDeLaMigration --project backend/ImmoSphere/ImmoSphere.Infrastructure --startup-project backend/ImmoSphere/ImmoSphere.Api --output-dir Persistence/Migrations
```

## Appliquer les migrations

La chaîne de connexion utilisée par l'API doit être configurée avant d'exécuter cette
commande.

```powershell
dotnet ef database update --project backend/ImmoSphere/ImmoSphere.Infrastructure --startup-project backend/ImmoSphere/ImmoSphere.Api
```

## Consulter les migrations

```powershell
dotnet ef migrations list --project backend/ImmoSphere/ImmoSphere.Infrastructure --startup-project backend/ImmoSphere/ImmoSphere.Api
```

## Supprimer la dernière migration non appliquée

Cette commande ne doit être utilisée que si la migration n'a pas encore été appliquée
à une base de données ni partagée avec l'équipe.

```powershell
dotnet ef migrations remove --project backend/ImmoSphere/ImmoSphere.Infrastructure --startup-project backend/ImmoSphere/ImmoSphere.Api
```
