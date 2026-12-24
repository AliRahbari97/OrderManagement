# Order Management

An order management system built with Domain-Driven Design as a set of microservices that communicate through RabbitMQ and run in Docker.

The system is split into three bounded contexts:

| Service | Responsibility | Status |
|---|---|---|
| **Ordering** | Order lifecycle: draft, placed, confirmed, rejected, cancelled | Running |
| **Discount** | Coupons, automatic promotions and coupon redemptions | Running |
| **Accounting** | Invoices, credit notes and double-entry journal entries | Running |

Each service owns its own database and never reads another service's data. Services integrate only through events published on RabbitMQ.

- [docs/domain-model.md](docs/domain-model.md): bounded contexts, aggregates, events and business rules
- [docs/architecture.md](docs/architecture.md): technical decisions and the design patterns used

## Tech stack

- .NET 10, C#
- PostgreSQL with EF Core (one database per service)
- ASP.NET Core Minimal APIs, ProblemDetails, OpenAPI with Scalar
- RabbitMQ with `RabbitMQ.Client`: transactional outbox, inbox, delayed retries and dead-letter queues
- OpenTelemetry tracing with Jaeger, ASP.NET Core health checks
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
    BuildingBlocks.Persistence         EF Core unit of work and per-key transaction lock
    BuildingBlocks.Outbox              Transactional outbox for EF Core: writer and dispatcher
    BuildingBlocks.Inbox               Inbox for EF Core: skips messages a consumer already processed
    BuildingBlocks.ServiceDefaults     Tracing, health checks and dead-letter endpoints for every API
  Services/
    Ordering/
      Ordering.Domain                  Order aggregate, value objects, domain events
      Ordering.Application             Commands, queries, integration event mapping and handlers
      Ordering.Infrastructure          EF Core, transactional outbox, RabbitMQ wiring
      Ordering.API                     HTTP endpoints
    Discount/
      Discount.Domain                  Coupon, CouponRedemption, Promotion, DiscountEvaluation, DiscountCalculator
      Discount.Application             Coupon and promotion management, OrderPlaced and OrderCancelled handlers
      Discount.Infrastructure          EF Core, transactional outbox, RabbitMQ wiring
      Discount.API                     HTTP endpoints for coupons, promotions and evaluations
    Accounting/
      Accounting.Domain                Invoice, CreditNote and JournalEntry aggregates, chart of accounts, posting
      Accounting.Application           Invoicing and crediting, queries, OrderConfirmed and OrderCancelled handlers
      Accounting.Infrastructure        EF Core, gap-free document numbering, RabbitMQ wiring
      Accounting.API                   HTTP endpoints for invoices, credit notes and the ledger
tests/
  BuildingBlocks.*.Tests             BuildingBlocks.Persistence.Tests runs on in-memory SQLite
  Ordering.Domain.Tests, Ordering.Application.Tests
  Discount.Domain.Tests, Discount.Application.Tests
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
| Discount API | http://localhost:5003/scalar |
| RabbitMQ management | http://localhost:15672, user `guest`, password `guest` |
| Jaeger (traces) | http://localhost:16686 |
| PostgreSQL | localhost:5432, user `postgres`, password `postgres` |

Each API creates its database schema with EF Core migrations when it starts.

### APIs from Visual Studio, infrastructure in Docker

```bash
docker compose up -d postgres rabbitmq jaeger
```

Then run `Ordering.API` (http://localhost:5230), `Discount.API` (http://localhost:5250) and `Accounting.API` (http://localhost:5240) from Visual Studio. Set all three as startup projects to run them together. The `.http` files in each API project contain ready-made requests.

### Try the whole flow

The ports below are the Docker ones. From Visual Studio use 5230, 5250 and 5240 instead. The `.http` files contain the same requests.

1. Create a coupon with the Discount API:

   ```http
   POST http://localhost:5003/api/coupons
   Content-Type: application/json

   {"code": "SUMMER10", "description": "Summer sale 10% off", "discountType": "Percentage", "value": 10,
    "currency": "EUR", "minimumOrderAmount": 50, "maxRedemptionsPerCustomer": 1}
   ```

2. With the Ordering API, create an order, add an item for 100 EUR with quantity 2 and place it with `{"couponCode": "SUMMER10"}`. Placing returns `202`: the discount is evaluated asynchronously.
3. Within a few seconds the order is `Confirmed` with a discount of 20 and a total of 180 (`GET /api/orders/{orderId}`).
4. `GET /api/evaluations/by-order/{orderId}` on the Discount API shows why: which coupon or promotion won, or why the coupon was rejected.
5. Accounting has issued the invoice: `GET /api/invoices/by-order/{orderId}` and `GET /api/ledger/trial-balance` on the Accounting API.

Other outcomes to try:

| Try | Result |
|---|---|
| Place a second order for the same customer with `SUMMER10` | `Rejected`: the coupon allows one use per customer |
| Place an order with an unknown code | `Rejected`: the coupon does not exist |
| Create a promotion, then place an order without a coupon | `Confirmed` with the promotion's discount |
| Place an order without a coupon when no promotion applies | `Confirmed` with a discount of 0 |
| Cancel a confirmed order (`POST /api/orders/{orderId}/cancel`) | The coupon use is given back (`redemptionCount` drops), the invoice is `Cancelled` and a credit note `CN-…` reverses it (`GET /api/credit-notes/by-order/{orderId}`) |
| Cancel an order while it is still `Placed` | No invoice is ever issued, and a coupon redeemed for it is given back |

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

```bash
dotnet ef migrations add <Name> --project src/Services/Discount/Discount.Infrastructure --output-dir Persistence/Migrations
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

Invoices are created only from `OrderConfirmedV1` events and credit notes only from `OrderCancelledV1` events. The API is read-only.

| Method | Route | Result |
|---|---|---|
| `GET` | `/api/invoices?customerId=&page=&pageSize=` | `200` with a page of invoices |
| `GET` | `/api/invoices/{invoiceId}` | `200` with the invoice, `404` if missing |
| `GET` | `/api/invoices/by-order/{orderId}` | `200` with the invoice of an order, `404` if not issued yet |
| `GET` | `/api/credit-notes?customerId=&page=&pageSize=` | `200` with a page of credit notes |
| `GET` | `/api/credit-notes/{creditNoteId}` | `200` with the credit note, `404` if missing |
| `GET` | `/api/credit-notes/by-order/{orderId}` | `200` with the credit note of an order, `404` if none |
| `GET` | `/api/ledger/journal-entries?page=&pageSize=` | `200` with a page of journal entries |
| `GET` | `/api/ledger/trial-balance` | `200` with debit and credit totals per account |

## Discount API

Discounts for orders are only evaluated from `OrderPlacedV1` events. The API manages coupons and promotions and shows the result per order.

| Method | Route | Result |
|---|---|---|
| `POST` | `/api/coupons` | `201` with the new coupon id, `409` if the code exists |
| `GET` | `/api/coupons?isActive=&page=&pageSize=` | `200` with a page of coupons |
| `GET` | `/api/coupons/{couponId}` | `200` with the coupon, `404` if missing |
| `POST` | `/api/coupons/{couponId}/activate` | `204` |
| `POST` | `/api/coupons/{couponId}/deactivate` | `204` |
| `POST` | `/api/promotions` | `201` with the new promotion id |
| `GET` | `/api/promotions?isActive=&page=&pageSize=` | `200` with a page of promotions |
| `GET` | `/api/promotions/{promotionId}` | `200` with the promotion, `404` if missing |
| `POST` | `/api/promotions/{promotionId}/activate` | `204` |
| `POST` | `/api/promotions/{promotionId}/deactivate` | `204` |
| `GET` | `/api/evaluations/by-order/{orderId}` | `200` with the discount decided for an order and when it was cancelled, `404` if not evaluated |

`discountType` is `Percentage` or `FixedAmount`. `currency` is required for a fixed amount and for a minimum order amount. `startsOn` defaults to now; without `endsOn` the coupon or promotion does not expire.

## Operations

Every API has the same operational endpoints:

| Method | Route | Result |
|---|---|---|
| `GET` | `/health/live` | `200` while the process runs |
| `GET` | `/health/ready` | `200` when PostgreSQL and RabbitMQ answer, `503` with the failing check otherwise |
| `GET` | `/admin/dead-letters` | `200` with each consumed queue and the number of messages in its dead-letter queue |
| `GET` | `/admin/dead-letters/{queue}?limit=` | `200` with the dead-lettered messages, their attempts and reason |
| `POST` | `/admin/dead-letters/{queue}/replay?limit=` | `200` with the number of messages moved back to the queue |

The dead-letter endpoints are on in Development only (`DeadLetters:AdminEndpoints`).

A failed message is retried after 5 seconds, 30 seconds and 2 minutes (`RabbitMq:RetryDelays`), then moved to `<queue>.dead-letter`. To see a trace, place an order and open Jaeger at http://localhost:16686, service `ordering`.

## Messages

| Event | Published by | Consumed by |
|---|---|---|
| `ordering.order-placed.v1` | Ordering | Discount |
| `ordering.order-confirmed.v1` | Ordering | Accounting |
| `ordering.order-rejected.v1` | Ordering | |
| `ordering.order-cancelled.v1` | Ordering | Discount and Accounting |
| `discount.discount-applied.v1` | Discount | Ordering |
| `discount.coupon-rejected.v1` | Discount | Ordering |

## Roadmap

| Phase | Scope | Status |
|---|---|---|
| 1 | Solution structure, building blocks, `Money`, Ordering domain and application layer | Done |
| 2 | Ordering persistence with EF Core and PostgreSQL, HTTP API, Docker Compose | Done |
| 3 | RabbitMQ integration, transactional outbox, Accounting service | Done |
| 4 | Discount service and the place, discount, confirm flow | Done |
| 5 | Cancellation and compensation across services | Done |
| 6 | Retries, dead-letter queues, inbox, health checks, tracing | Done |

## Known limitations

- There is no Catalog service, so the unit price of an order item is supplied by the client. In a production system the price would come from a trusted pricing source.
- Customer, Payment, Shipping, Inventory and Tax are out of scope.
- There is no authentication yet.
- Database credentials in `docker-compose.yml` and `appsettings.Development.json` are for local development only.
- Migrations run on startup for convenience. A production deployment would run them as a separate step.
- A consumer's queue is created when the service first starts. Events published before that are not delivered to it.
- The dead-letter admin endpoints have no authentication, so they are on in Development only.
- Processed rows in `outbox_messages` and `inbox_messages` are kept forever. A production system would delete them after a retention period.
- Every failure except an unreadable message is retried, including business rule failures that will fail each time.
- Every trace is recorded. A busy production system would sample.
- A credit note always cancels the whole invoice. Partial refunds are out of scope.
