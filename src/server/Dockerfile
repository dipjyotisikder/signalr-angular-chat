# BUILD STAGE
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build

WORKDIR /src

# Restore first, so this layer stays cached until a project file changes.
COPY Directory.Build.props .
COPY signalr.api/SignalR.Api.csproj signalr.api/
RUN dotnet restore signalr.api/SignalR.Api.csproj

COPY signalr.api/ signalr.api/
RUN dotnet publish signalr.api/SignalR.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:RunAnalyzers=false

# RUNTIME STAGE
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime

WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=5000

# The SQLite database lives here. Compose mounts a volume on it.
RUN mkdir /app/data && chown $APP_UID /app/data

COPY --from=build /app/publish .

USER $APP_UID

EXPOSE 5000

ENTRYPOINT ["dotnet", "SignalR.Api.dll"]
