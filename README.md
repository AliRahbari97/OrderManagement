# Order Management

An order management system built with Domain-Driven Design as a set of microservices that communicate through RabbitMQ and run in Docker.

The system is split into three bounded contexts:

| Service | Responsibility |
|---|---|
| **Ordering** | Order lifecycle: draft, placed, confirmed, rejected, cancelled |
| **Discount** | Coupons, automatic promotions and coupon redemptions |
| **Accounting** | Invoices, credit notes and double-entry journal entries |

Each service owns its own database and never reads another service's data. Services integrate only through events published on RabbitMQ.

See [docs/domain-model.md](docs/domain-model.md) for the full domain model, the event flow and the business rules.

## Tech stack

- .NET 10, C#
- PostgreSQL with EF Core (one database per service)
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

## Build and test

```bash
dotnet build OrderManagement.slnx
dotnet test OrderManagement.slnx
```

## Roadmap

| Phase | Scope | Status |
|---|---|---|
| 1 | Solution structure, building blocks, `Money`, Ordering domain and application layer | Done |
| 2 | Ordering persistence with EF Core and PostgreSQL, HTTP API, Docker Compose | Planned |
| 3 | RabbitMQ integration, transactional outbox, Accounting service | Planned |
| 4 | Discount service and the place, discount, confirm flow | Planned |
| 5 | Cancellation and compensation across services | Planned |
| 6 | Retries, dead-letter queues, inbox, health checks, tracing | Planned |

## Known limitations

- There is no Catalog service, so the unit price of an order item is supplied by the client. In a production system the price would come from a trusted pricing source.
- Customer, Payment, Shipping, Inventory and Tax are out of scope.
