# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY test-france-billet.sln ./
COPY backend/Backend.csproj backend/
COPY backend/Domain/Domain.csproj backend/Domain/
COPY backend/Application/Application.csproj backend/Application/
COPY backend/Infrastructure/Infrastructure.csproj backend/Infrastructure/
COPY backend/tests/StockManagement.Domain.Tests/StockManagement.Domain.Tests.csproj backend/tests/StockManagement.Domain.Tests/
COPY backend/tests/StockManagement.Application.Tests/StockManagement.Application.Tests.csproj backend/tests/StockManagement.Application.Tests/
RUN dotnet restore test-france-billet.sln

COPY backend/ backend/
RUN dotnet publish backend/Backend.csproj \
    --configuration Release \
    --output /app/out \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080

RUN mkdir -p /app/data \
    && chown -R "$APP_UID:$APP_UID" /app

COPY --from=build /app/out/ ./

USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "Backend.dll"]
