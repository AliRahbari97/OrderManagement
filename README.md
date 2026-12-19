# Order Management

An order management system built with Domain-Driven Design as a set of microservices that communicate through RabbitMQ and run in Docker.

The system is split into three bounded contexts:

| Service | Responsibility | Status |
|---|---|---|
| **Ordering** | Order lifecycle: draft, placed, confirmed, rejected, cancelled | Running |
| **Discount** | Coupons, automatic promotions and coupon redemptions | Planned (phase 4) |
| **Accounting** | Invoices, credit notes and double-entry journal entries | Running |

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
    BuildingBlocks.Domain              Entity, AggregateRoot, ValueObject, Money, DomainException
    BuildingBlocks.Application         Command handlers, decorators, unit of work, paging
    BuildingBlocks.Contracts           Versioned integration events shared between services
    BuildingBlocks.Messaging           Messaging abstractions: IEventBus, IIntegrationEventHandler
    BuildingBlocks.Messaging.RabbitMq  RabbitMQ publisher, consumers and topology
  Services/
    Ordering/
      Ordering.Domain                  Order aggregate, value objects, domain events
      Ordering.Application             Commands, queries, integration event mapping and handlers
      Ordering.Infrastructure          EF Core, transactional outbox, RabbitMQ wiring
      Ordering.API                     HTTP endpoints
    Accounting/
      Accounting.Domain                Invoice and JournalEntry aggregates, chart of accounts, posting
      Accounting.Application           Invoice issuing, queries, OrderConfirmed handler
      Accounting.Infrastructure        EF Core, gap-free invoice numbering, RabbitMQ wiring
      Accounting.API                   HTTP endpoints for invoices and the ledger
tests/
  BuildingBlocks.*.Tests
  Ordering.Domain.Tests, Ordering.Application.Tests
  Accounting.Domain.Tests, Accounting.Application.Tests
```

Each service follows the same layering. Dependencies point inwards: `API -> Infrastructure -> Application -> Domain`. The domain layer has no dependency on any framework.

## Running

### Everything in Docker

```bash
docker compose up --build
```

| Service | Address |
|---|---|
| Ordering API | http://localhost:5001/scalar |
| Accounting API | http://localhost:5002/scalar |
| RabbitMQ management | http://localhost:15672, user `guest`, password `guest` |
| PostgreSQL | localhost:5432, user `postgres`, password `postgres` |

Each API creates its database schema with EF Core migrations when it starts.

### APIs from Visual Studio, infrastructure in Docker

```bash
docker compose up -d postgres rabbitmq
```

Then run `Ordering.API` (http://localhost:5230) and `Accounting.API` (http://localhost:5240) from Visual Studio. Set both as startup projects to run them together. The `.http` files in each API project contain ready-made requests.

### Try the whole flow

Until the Discount service exists, its reply can be sent by hand from the RabbitMQ management UI.

1. Create an order, add an item and place it with the Ordering API.
2. Open http://localhost:15672, go to **Exchanges**, choose `ordermanagement.events` and open **Publish message**.
3. Set **Routing key** to `discount.discount-applied.v1`, add the property `type` = `discount.discount-applied.v1`, and use this payload with your order id:

   ```json
   {"orderId": "<order id>", "amount": 10, "currency": "EUR", "couponCode": "SUMMER10", "description": "Summer sale"}
   ```

4. The order becomes `Confirmed`. Ordering publishes `OrderConfirmedV1` through its outbox.
5. Accounting issues an invoice. Check `GET /api/invoices/by-order/{orderId}` and `GET /api/ledger/trial-balance` on the Accounting API.

### Build and test

```bash
dotnet build OrderManagement.slnx
dotnet test OrderManagement.slnx
```

### Migrations

```bash
dotnet ef migrations add <Name> --project src/Services/Ordering/Ordering.Infrastructure --output-dir Persistence/Migrations
```

```bash
dotnet ef migrations add <Name> --project src/Services/Accounting/Accounting.Infrastructure --output-dir Persistence/Migrations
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

## Accounting API

Invoices are created only from `OrderConfirmedV1` events. The API is read-only.

| Method | Route | Result |
|---|---|---|
| `GET` | `/api/invoices?customerId=&page=&pageSize=` | `200` with a page of invoices |
| `GET` | `/api/invoices/{invoiceId}` | `200` with the invoice, `404` if missing |
| `GET` | `/api/invoices/by-order/{orderId}` | `200` with the invoice of an order, `404` if not issued yet |
| `GET` | `/api/ledger/journal-entries?page=&pageSize=` | `200` with a page of journal entries |
| `GET` | `/api/ledger/trial-balance` | `200` with debit and credit totals per account |

## Messages

| Event | Published by | Consumed by |
|---|---|---|
| `ordering.order-placed.v1` | Ordering | Discount (phase 4) |
| `ordering.order-confirmed.v1` | Ordering | Accounting |
| `ordering.order-rejected.v1` | Ordering | |
| `ordering.order-cancelled.v1` | Ordering | Discount and Accounting (phase 5) |
| `discount.discount-applied.v1` | Discount (phase 4) | Ordering |
| `discount.coupon-rejected.v1` | Discount (phase 4) | Ordering |

## Roadmap

| Phase | Scope | Status |
|---|---|---|
| 1 | Solution structure, building blocks, `Money`, Ordering domain and application layer | Done |
| 2 | Ordering persistence with EF Core and PostgreSQL, HTTP API, Docker Compose | Done |
| 3 | RabbitMQ integration, transactional outbox, Accounting service | Done |
| 4 | Discount service and the place, discount, confirm flow | Planned |
| 5 | Cancellation and compensation across services | Planned |
| 6 | Retries, dead-letter queues, inbox, health checks, tracing | Planned |

## Known limitations

- There is no Catalog service, so the unit price of an order item is supplied by the client. In a production system the price would come from a trusted pricing source.
- Customer, Payment, Shipping, Inventory and Tax are out of scope.
- There is no authentication yet.
- Database credentials in `docker-compose.yml` and `appsettings.Development.json` are for local development only.
- Migrations run on startup for convenience. A production deployment would run them as a separate step.
- A consumer's queue is created when the service first starts. Events published before that are not delivered to it.
- A message that fails is moved to a dead-letter queue straight away. Retries with backoff come in phase 6.
