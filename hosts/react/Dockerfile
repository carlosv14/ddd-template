# Builds the React app and the API, then serves both from one ASP.NET Core container.
FROM node:24-alpine AS web-build
WORKDIR /app/web

COPY src/DddTemplate.Web/package.json src/DddTemplate.Web/package-lock.json ./
RUN npm ci

COPY src/DddTemplate.Web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api-build
WORKDIR /src

COPY NuGet.config Directory.Build.props Directory.Packages.props global.json .editorconfig ./
COPY src/DddTemplate.Domain.Shared/DddTemplate.Domain.Shared.csproj src/DddTemplate.Domain.Shared/
COPY src/DddTemplate.Domain/DddTemplate.Domain.csproj src/DddTemplate.Domain/
COPY src/DddTemplate.Application.Contracts/DddTemplate.Application.Contracts.csproj src/DddTemplate.Application.Contracts/
COPY src/DddTemplate.Application/DddTemplate.Application.csproj src/DddTemplate.Application/
COPY src/DddTemplate.EntityFrameworkCore/DddTemplate.EntityFrameworkCore.csproj src/DddTemplate.EntityFrameworkCore/
COPY src/DddTemplate.ServiceDefaults/DddTemplate.ServiceDefaults.csproj src/DddTemplate.ServiceDefaults/
COPY src/DddTemplate.AspNetCore/DddTemplate.AspNetCore.csproj src/DddTemplate.AspNetCore/
COPY src/DddTemplate.Api/DddTemplate.Api.csproj src/DddTemplate.Api/

RUN dotnet restore src/DddTemplate.Api/DddTemplate.Api.csproj

COPY src/DddTemplate.Domain.Shared/ src/DddTemplate.Domain.Shared/
COPY src/DddTemplate.Domain/ src/DddTemplate.Domain/
COPY src/DddTemplate.Application.Contracts/ src/DddTemplate.Application.Contracts/
COPY src/DddTemplate.Application/ src/DddTemplate.Application/
COPY src/DddTemplate.EntityFrameworkCore/ src/DddTemplate.EntityFrameworkCore/
COPY src/DddTemplate.ServiceDefaults/ src/DddTemplate.ServiceDefaults/
COPY src/DddTemplate.AspNetCore/ src/DddTemplate.AspNetCore/
COPY src/DddTemplate.Api/ src/DddTemplate.Api/

RUN dotnet publish src/DddTemplate.Api/DddTemplate.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

#if (IsSqlite)
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /data \
    && chown -R "$APP_UID:$APP_UID" /data
#else
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
#endif

COPY --from=api-build --chown=$APP_UID:$APP_UID /app/publish ./
COPY --from=web-build --chown=$APP_UID:$APP_UID /app/web/dist ./wwwroot

ENV ASPNETCORE_HTTP_PORTS=8080
#if (IsSqlite)
ENV ConnectionStrings__DefaultConnection="Data Source=/data/dddtemplate.db"
#endif

EXPOSE 8080
#if (IsSqlite)
VOLUME ["/data"]
#endif
USER $APP_UID

# Liveness only: the image cannot know its deployment's dependencies; docker-compose.yml checks readiness.
HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
    CMD ["curl", "-fsS", "http://127.0.0.1:8080/health/live"]

ENTRYPOINT ["dotnet", "DddTemplate.Api.dll"]
