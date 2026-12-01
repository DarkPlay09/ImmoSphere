
# Compilation ASP.NET Core 10
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY . .

# Restaurer les dépendances
RUN dotnet restore ImmoSphere.Api/ImmoSphere.Api.csproj

# Compiler et publier le backend
RUN dotnet publish ImmoSphere.Api/ImmoSphere.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

# Installer Entity Framework Core CLI
RUN dotnet tool install \
    --tool-path /tools \
    dotnet-ef \
    --version 10.0.0

# Générer le bundle de migrations pour Linux
RUN ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_ENVIRONMENT=Production \
    /tools/dotnet-ef migrations bundle \
    --project ImmoSphere.Infrastructure/ImmoSphere.Infrastructure.csproj \
    --startup-project ImmoSphere.Api/ImmoSphere.Api.csproj \
    --context ApplicationDbContext \
    --configuration Release \
    --self-contained \
    --target-runtime linux-x64 \
    --output /app/efbundle

# ==========================================
# Image finale de production
# ==========================================

FROM mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=8080

# Copier l'application
COPY --from=build /app/publish .

# Copier l'exécutable de migration
COPY --from=build --chmod=755 /app/efbundle ./efbundle

# Exécuter avec un utilisateur non-root
USER $APP_UID

EXPOSE 8080

ENTRYPOINT ["dotnet", "ImmoSphere.Api.dll"]