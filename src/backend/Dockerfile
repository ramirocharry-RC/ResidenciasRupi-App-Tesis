# API de Rupi. Se construye desde la raíz del repo: docker build -f src/backend/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/backend/Rupi.Api/Rupi.Api.csproj Rupi.Api/
RUN dotnet restore Rupi.Api/Rupi.Api.csproj
COPY src/backend/Rupi.Api/ Rupi.Api/
# Las migraciones de la base (ADR-011) van incrustadas en la API: el csproj las busca en ../../db/migraciones.
COPY src/db/migraciones/ /db/migraciones/
RUN dotnet publish Rupi.Api/Rupi.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080 ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Rupi.Api.dll"]
