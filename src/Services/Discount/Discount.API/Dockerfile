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
COPY src/BuildingBlocks/BuildingBlocks.Outbox/BuildingBlocks.Outbox.csproj src/BuildingBlocks/BuildingBlocks.Outbox/
COPY src/Services/Discount/Discount.Domain/Discount.Domain.csproj src/Services/Discount/Discount.Domain/
COPY src/Services/Discount/Discount.Application/Discount.Application.csproj src/Services/Discount/Discount.Application/
COPY src/Services/Discount/Discount.Infrastructure/Discount.Infrastructure.csproj src/Services/Discount/Discount.Infrastructure/
COPY src/Services/Discount/Discount.API/Discount.API.csproj src/Services/Discount/Discount.API/
RUN dotnet restore src/Services/Discount/Discount.API/Discount.API.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Discount/ src/Services/Discount/
RUN dotnet publish src/Services/Discount/Discount.API/Discount.API.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Discount.API.dll"]
