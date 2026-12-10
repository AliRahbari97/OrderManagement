# Order Management

An order management system built with Domain-Driven Design as a set of microservices that communicate through RabbitMQ and run in Docker.

The system is split into three bounded contexts:

| Service | Responsibility |
|---|---|
| **Ordering** | Order lifecycle: draft, placed, confirmed, rejected, cancelled |
| **Discount** | Coupons, automatic promotions and coupon redemptions |
| **Accounting** | Invoices, credit notes and double-entry journal entries |

Each service owns its own database and never reads another service's data. Services integrate only through events published on RabbitMQ.

- [docs/domain-model.md](docs/domain-model.md): bounded contexts, aggregates, events and business rules
- [docs/architecture.md](docs/architecture.md): technical decisions and the design patterns used

## Tech stack

- .NET 10, C#
- PostgreSQL with EF Core (one database per service)
- ASP.NET Core Minimal APIs, ProblemDetails, OpenAPI with Scalar
- RabbitMQ with `RabbitMQ.Client`, transactional outbox and idempotent consumers
- Docker Compose
- xUnit

## Solution structure

```
src/
  BuildingBlocks/
    BuildingBlocks.Domain          Entity, AggregateRoot, ValueObject, Money, DomainException
  Services/
    Ordering/
      Ordering.Domain              Order aggregate, value objects, domain events
      Ordering.Application         Commands, handlers, repository abstraction
      Ordering.Infrastructure      Persistence and messaging
      Ordering.API                 HTTP endpoints
tests/
  BuildingBlocks.Domain.Tests
  Ordering.Domain.Tests
  Ordering.Application.Tests
```

Each service follows the same layering. Dependencies point inwards: `API -> Infrastructure -> Application -> Domain`. The domain layer has no dependency on any framework.

## Running

### Everything in Docker

```bash
docker compose up --build
```

| Service | Address |
|---|---|
| Ordering API | http://localhost:5001 |
| API reference (Scalar) | http://localhost:5001/scalar |
| PostgreSQL | localhost:5432, user `postgres`, password `postgres` |

The database schema is created by EF Core migrations when the API starts.

### API from Visual Studio, database in Docker

```bash
docker compose up -d postgres
```

Then run `Ordering.API` from Visual Studio. It listens on http://localhost:5230 and opens the Scalar API reference. `Ordering.API.http` contains a ready-made request flow.

### Build and test

```bash
dotnet build OrderManagement.slnx
dotnet test OrderManagement.slnx
```

### Migrations

```bash
dotnet ef migrations add <Name> --project src/Services/Ordering/Ordering.Infrastructure --output-dir Persistence/Migrations
```

## Ordering API

| Method | Route | Result |
|---|---|---|
| `POST` | `/api/orders` | `201` with the new order id |
| `GET` | `/api/orders?status=&customerId=&page=&pageSize=` | `200` with a page of orders |
| `GET` | `/api/orders/{orderId}` | `200` with the order, `404` if missing |
| `POST` | `/api/orders/{orderId}/items` | `204` |
| `DELETE` | `/api/orders/{orderId}/items/{productId}` | `204` |
| `POST` | `/api/orders/{orderId}/place` | `202`, the discount is evaluated asynchronously |
| `POST` | `/api/orders/{orderId}/cancel` | `204` |

Errors are returned as ProblemDetails:

| Status | Cause |
|---|---|
| `400` | Invalid input |
| `404` | Order not found |
| `409` | The order was changed by another request at the same time |
| `422` | A business rule was violated, for example adding an item to a placed order |

## Roadmap

| Phase | Scope | Status |
|---|---|---|
| 1 | Solution structure, building blocks, `Money`, Ordering domain and application layer | Done |
| 2 | Ordering persistence with EF Core and PostgreSQL, HTTP API, Docker Compose | Done |
| 3 | RabbitMQ integration, transactional outbox, Accounting service | Planned |
| 4 | Discount service and the place, discount, confirm flow | Planned |
| 5 | Cancellation and compensation across services | Planned |
| 6 | Retries, dead-letter queues, inbox, health checks, tracing | Planned |

## Known limitations

- There is no Catalog service, so the unit price of an order item is supplied by the client. In a production system the price would come from a trusted pricing source.
- Customer, Payment, Shipping, Inventory and Tax are out of scope.
- There is no authentication yet.
- Database credentials in `docker-compose.yml` and `appsettings.Development.json` are for local development only.
- Migrations run on startup for convenience. A production deployment would run them as a separate step.
