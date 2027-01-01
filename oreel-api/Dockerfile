# syntax=docker/dockerfile:1
# One image for both oreel-api processes. It starts the HTTP API by default; the worker service
# overrides the command (see render.yaml).

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Restore first so package downloads are cached until a project file or package version changes.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/BuildingBlocks/Oreel.Common/Oreel.Common.csproj src/BuildingBlocks/Oreel.Common/
COPY src/BuildingBlocks/Oreel.EventBus/Oreel.EventBus.csproj src/BuildingBlocks/Oreel.EventBus/
COPY src/BuildingBlocks/Oreel.Persistence/Oreel.Persistence.csproj src/BuildingBlocks/Oreel.Persistence/
COPY src/BuildingBlocks/Oreel.SharedKernel/Oreel.SharedKernel.csproj src/BuildingBlocks/Oreel.SharedKernel/
COPY src/Modules/Oreel.Catalog.Contracts/Oreel.Catalog.Contracts.csproj src/Modules/Oreel.Catalog.Contracts/
COPY src/Modules/Oreel.Catalog/Oreel.Catalog.csproj src/Modules/Oreel.Catalog/
COPY src/Modules/Oreel.Identity.Contracts/Oreel.Identity.Contracts.csproj src/Modules/Oreel.Identity.Contracts/
COPY src/Modules/Oreel.Identity/Oreel.Identity.csproj src/Modules/Oreel.Identity/
COPY src/Modules/Oreel.Notifications/Oreel.Notifications.csproj src/Modules/Oreel.Notifications/
COPY src/Modules/Oreel.Orders.Contracts/Oreel.Orders.Contracts.csproj src/Modules/Oreel.Orders.Contracts/
COPY src/Modules/Oreel.Orders/Oreel.Orders.csproj src/Modules/Oreel.Orders/
COPY src/Modules/Oreel.Payments.Contracts/Oreel.Payments.Contracts.csproj src/Modules/Oreel.Payments.Contracts/
COPY src/Modules/Oreel.Payments/Oreel.Payments.csproj src/Modules/Oreel.Payments/
COPY src/Modules/Oreel.Reviews.Contracts/Oreel.Reviews.Contracts.csproj src/Modules/Oreel.Reviews.Contracts/
COPY src/Modules/Oreel.Reviews/Oreel.Reviews.csproj src/Modules/Oreel.Reviews/
COPY src/Modules/Oreel.Social/Oreel.Social.csproj src/Modules/Oreel.Social/
COPY src/Oreel.Api/Oreel.Api.csproj src/Oreel.Api/
COPY src/Oreel.Worker/Oreel.Worker.csproj src/Oreel.Worker/
RUN dotnet restore src/Oreel.Api/Oreel.Api.csproj \
 && dotnet restore src/Oreel.Worker/Oreel.Worker.csproj

COPY src/ src/
RUN dotnet publish src/Oreel.Api/Oreel.Api.csproj -c Release --no-restore -o /app/api -p:UseAppHost=false \
 && dotnet publish src/Oreel.Worker/Oreel.Worker.csproj -c Release --no-restore -o /app/worker -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
COPY --from=build /app /app

# Render routes traffic to port 10000 unless told otherwise.
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000

# The base image's unprivileged user.
USER $APP_UID
WORKDIR /app/api
CMD ["dotnet", "Oreel.Api.dll"]
