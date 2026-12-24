FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/BuildingBlocks/BuildingBlocks.Domain/BuildingBlocks.Domain.csproj src/BuildingBlocks/BuildingBlocks.Domain/
COPY src/BuildingBlocks/BuildingBlocks.Application/BuildingBlocks.Application.csproj src/BuildingBlocks/BuildingBlocks.Application/
COPY src/BuildingBlocks/BuildingBlocks.Contracts/BuildingBlocks.Contracts.csproj src/BuildingBlocks/BuildingBlocks.Contracts/
COPY src/BuildingBlocks/BuildingBlocks.Messaging/BuildingBlocks.Messaging.csproj src/BuildingBlocks/BuildingBlocks.Messaging/
COPY src/BuildingBlocks/BuildingBlocks.Inbox/BuildingBlocks.Inbox.csproj src/BuildingBlocks/BuildingBlocks.Inbox/
COPY src/BuildingBlocks/BuildingBlocks.Messaging.RabbitMq/BuildingBlocks.Messaging.RabbitMq.csproj src/BuildingBlocks/BuildingBlocks.Messaging.RabbitMq/
COPY src/BuildingBlocks/BuildingBlocks.Persistence/BuildingBlocks.Persistence.csproj src/BuildingBlocks/BuildingBlocks.Persistence/
COPY src/BuildingBlocks/BuildingBlocks.ServiceDefaults/BuildingBlocks.ServiceDefaults.csproj src/BuildingBlocks/BuildingBlocks.ServiceDefaults/
COPY src/Services/Accounting/Accounting.Domain/Accounting.Domain.csproj src/Services/Accounting/Accounting.Domain/
COPY src/Services/Accounting/Accounting.Application/Accounting.Application.csproj src/Services/Accounting/Accounting.Application/
COPY src/Services/Accounting/Accounting.Infrastructure/Accounting.Infrastructure.csproj src/Services/Accounting/Accounting.Infrastructure/
COPY src/Services/Accounting/Accounting.API/Accounting.API.csproj src/Services/Accounting/Accounting.API/
RUN dotnet restore src/Services/Accounting/Accounting.API/Accounting.API.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Accounting/ src/Services/Accounting/
RUN dotnet publish src/Services/Accounting/Accounting.API/Accounting.API.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Accounting.API.dll"]
