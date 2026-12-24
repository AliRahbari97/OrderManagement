# Architecture

## Layers

Each service is split into four projects. Dependencies point inwards.

| Layer | Contains | Depends on |
|---|---|---|
| Domain | Aggregates, entities, value objects, domain events, business rules | BuildingBlocks.Domain only |
| Application | Commands, handlers, query contracts, repository and unit of work abstractions | Domain |
| Infrastructure | EF Core, PostgreSQL, repository and query implementations, migrations | Application, Domain |
| API | HTTP endpoints, error mapping, composition root | Application, Infrastructure |

The domain layer has no reference to EF Core, ASP.NET Core or any other framework.

Shared code lives in building blocks that every service references:

| Building block | Contains | Used by |
|---|---|---|
| BuildingBlocks.Domain | `Entity`, `AggregateRoot`, `ValueObject`, `Money`, `DomainException` | Domain layers |
| BuildingBlocks.Application | `ICommandHandler`, decorators, `IUnitOfWork`, `ITransactionLock`, paging | Application layers |
| BuildingBlocks.Contracts | Versioned integration events | Application layers |
| BuildingBlocks.Messaging | `IEventBus`, `IIntegrationEventHandler`, `IInbox`, `IDeadLetterQueues`, serialization, trace context | Application layers |
| BuildingBlocks.Messaging.RabbitMq | RabbitMQ publisher, consumers, topology | Infrastructure layers |
| BuildingBlocks.Persistence | `EfCoreUnitOfWork<TDbContext>`, `IBeforeCommitHook<TDbContext>`, `PostgresTransactionLock<TDbContext>` | Infrastructure layers |
| BuildingBlocks.Outbox | Outbox message, writer and dispatcher for EF Core | Infrastructure layers |
| BuildingBlocks.Inbox | Inbox message and recorder for EF Core | Infrastructure layers |
| BuildingBlocks.ServiceDefaults | Tracing, health checks, dead-letter admin endpoints | API layers |

Application layers never reference RabbitMQ. Only infrastructure does.

## Commands and the decorator pipeline

Every use case is a command handler implementing `ICommandHandler<TCommand>` or `ICommandHandler<TCommand, TResult>`. A handler only loads an aggregate, calls a domain method and, for new aggregates, adds it to the repository. It never saves.

Cross-cutting concerns are added with the Decorator pattern. Each handler is wrapped at registration time:

```
LoggingCommandHandlerDecorator
  -> UnitOfWorkCommandHandlerDecorator
    -> PlaceOrderCommandHandler
```

- **Logging** records the command name, duration and failures.
- **Unit of work** opens a database transaction before the handler runs, saves and commits after it succeeds, and rolls back if it throws.

Every service uses the same `EfCoreUnitOfWork<TDbContext>` from `BuildingBlocks.Persistence`, registered with `AddEfCoreUnitOfWork<TDbContext>()`. It knows nothing about messaging. Work that must happen just before saving, inside the transaction, plugs in as an `IBeforeCommitHook<TDbContext>`; the outbox writer is one.

The transaction covers the whole handler, not only the final save. Accounting needs this: the invoice number is taken from the database during the handler and must roll back together with the invoice.

Handlers are discovered and decorated with Scrutor. A mediator library was not used: the decorators give the same pipeline in a few small classes without a dependency.

## Messaging

### Topology

```
                              ordermanagement.events (topic exchange)
                                            |
                routing key = event name, for example ordering.order-confirmed.v1
                                            |
  ordering.order-placed.v1 ------------> discount.order-placed
  ordering.order-confirmed.v1 ---------> accounting.order-confirmed
  ordering.order-cancelled.v1 -----+---> discount.order-cancelled
                                   +---> accounting.order-cancelled
  discount.discount-applied.v1 --------> ordering.discount-applied
  discount.coupon-rejected.v1 ---------> ordering.coupon-rejected

  Every queue also has retry queues <queue>.retry.5s, .retry.30s and .retry.2m, and a <queue>.dead-letter
  queue behind the ordermanagement.dead-letter exchange.
```

- Publishers send every event to one topic exchange. The routing key is the event name.
- Each consumer owns one durable quorum queue per event it handles, named `<service>.<event>`. Several services can subscribe to the same event, each with its own queue.
- A message whose handler fails is retried later and, if it keeps failing, moved into the queue's dead-letter queue (see [Retries and dead letters](#retries-and-dead-letters)). It is kept for inspection instead of being lost or blocking the queue.
- Consumers use a prefetch of one, so each queue is processed one message at a time, in order.
- Messages are persistent and published with publisher confirms: a publish succeeds only after RabbitMQ has stored the message.

### Contracts

Integration events are versioned records in `BuildingBlocks.Contracts`, for example `OrderConfirmedV1`. Each declares its name as a static member (`ordering.order-confirmed.v1`), which is used as the routing key and the AMQP `type`. A breaking change becomes a new version, so old and new consumers can run side by side.

Events carry the data their consumers need (event-carried state transfer). `OrderConfirmedV1` includes the lines and amounts, so Accounting never calls back into Ordering.

Domain events and integration events are separate. Domain events stay inside a service and can change freely; integration events are a published contract.

### Transactional outbox

Saving an order and publishing an event are two different systems. If the service crashed between them, an event could be lost, or published for a change that was never saved.

Ordering and Discount avoid this with an outbox, shared through `BuildingBlocks.Outbox`:

1. When the unit of work commits, the outbox writer runs as a before-commit hook: the domain events of every tracked aggregate are converted into integration events and inserted into the service's `outbox_messages` table **in the same transaction** as the change. Each service supplies an `IDomainEventMapper` that decides which domain events are published and how.
2. `OutboxDispatcher<TDbContext>` reads unpublished rows every few seconds, publishes them and marks them as processed.
3. Rows are locked with `FOR UPDATE SKIP LOCKED`, so several instances of the service can dispatch in parallel without publishing a message twice.
4. If publishing fails, the error and attempt count are recorded and the batch stops, which keeps the original order. The message is retried on the next run.

This gives **at-least-once** delivery: an event is never lost, but may be delivered more than once.

### Idempotent consumers

Because delivery is at least once, every handler must tolerate duplicates. There are two layers.

**Inbox.** Every consumer records the message id and its queue in `inbox_messages`, as a before-commit hook in the same transaction as the handler's changes. Before handling a message, the consumer checks the inbox and acknowledges a duplicate without running the handler. If the handler fails, the record rolls back with its changes and the message is processed again. Two instances handling the same message at once collide on the key `(message_id, consumer)`; the loser's message is retried and then skipped. The key includes the consumer because several queues receive the same message.

**Business keys.** The inbox protects against the same message twice, not against two different messages meaning the same thing, such as an event published again by hand with a new id. So each handler is also idempotent by its own business key. Accounting issues at most one invoice per order: the handler checks for an existing invoice first, and a unique index on `invoices.order_id` enforces it in the database. Applying the same discount result twice to an order has no effect either. Discount evaluates each order once: the handler checks for an existing evaluation first, and a unique index on `discount_evaluations.order_id` enforces it, so a redelivered `OrderPlaced` never redeems a coupon twice.

### Correlation and tracing

Every integration event about an order uses the order id as its AMQP correlation id. Consumers add the message id, event name, correlation id and attempt to their logging scope.

Each service also traces with OpenTelemetry: HTTP requests, PostgreSQL commands, and every publish and consume. A trace normally breaks at an outbox, because the event is published later by a background job, not by the request. To keep it whole:

1. When an event is raised, `OutgoingMessage` captures the current W3C trace context.
2. The outbox stores it in `outbox_messages.trace_parent`.
3. The dispatcher's publish span uses it as its parent and sends it in the `traceparent` AMQP header.
4. The consumer's span is a child of the publish span, so the handler's database work, and the events it raises, join the same trace.

One placed order is then a single trace in Jaeger (http://localhost:16686):

```
[ordering]   POST /api/orders/{orderId}/place
[ordering]     ordering.order-placed.v1 publish
[discount]       ordering.order-placed.v1 process
[discount]         discount.discount-applied.v1 publish
[ordering]           discount.discount-applied.v1 process
[ordering]             ordering.order-confirmed.v1 publish
[accounting]             ordering.order-confirmed.v1 process
```

Traces are exported over OTLP only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set. Log entries carry the trace and span ids.

### Retries and dead letters

A handler can fail for a reason that goes away: the database restarts, a connection drops. Retrying at once would usually fail again, and retrying in process would block the queue, which is consumed one message at a time. So a failed message waits outside the queue:

1. The consumer publishes a copy to the retry queue for the next delay, `<queue>.retry.5s`, then `.retry.30s`, then `.retry.2m`, with the `x-attempt` header increased. It acknowledges the original only after RabbitMQ confirms the copy.
2. Nobody consumes a retry queue. Its fixed TTL expires the message, which is dead-lettered through the default exchange straight back to the original queue.
3. After the last delay, the message goes to `<queue>.dead-letter`.

One queue per delay keeps expiry in order: every message in a queue waits the same time, so none waits behind a longer delay. Waiting messages are stored by RabbitMQ, so they survive a restart of the service. The retry queues use at-least-once dead-lettering, so an expired message is moved, never dropped.

A message that cannot be read (malformed JSON) is dead-lettered at once, since no retry can fix it. Every other failure is retried. A business rule failure will fail each time, but retrying it costs only a few delayed attempts, while treating a temporary failure as permanent would park a message that would have succeeded.

The delays are set with `RabbitMq:RetryDelays`.

**Dead-letter tooling.** `/admin/dead-letters` lists the service's dead-letter queues with their message counts. `GET /admin/dead-letters/{queue}` shows the messages with their attempts and reason, and `POST /admin/dead-letters/{queue}/replay` moves them back with a fresh attempt count. Replaying is safe because consumers are idempotent. Only the service's own queues can be reached. The endpoints are on in Development only, because there is no authentication yet.

Peeking does not requeue messages. A quorum queue counts every requeue, and in RabbitMQ 4 it drops a message that reaches its delivery limit of 20; a dead-letter queue has nowhere further to send it. So a peeked message is published again to the back of the queue and the original acknowledged. As everywhere, the copy is confirmed before the original goes, so a failure duplicates a message rather than losing one.

### Health checks

| Endpoint | Checks | Use |
|---|---|---|
| `/health/live` | The process runs | Restart the service if it fails |
| `/health/ready` | PostgreSQL and RabbitMQ answer within 5 seconds | Send traffic only while it passes |

Both answer with JSON listing every check. The database check stops waiting at its deadline instead of only cancelling: against a frozen database, Npgsql's cancellation needs an answer too, the driver can block before returning its task, and closing the connection blocks as well. So the probe starts on the thread pool, uses a `DbContext` of its own, and is abandoned at the deadline. Without this, the readiness probe hung on exactly the failure it exists to report.

## Accounting

### Gap-free document numbers

Invoice numbers (`INV-2026-000123`) and credit note numbers (`CN-2026-000001`) must each be sequential without gaps. A PostgreSQL sequence is not enough: a number taken by a transaction that rolls back is lost.

Numbers come from `accounting.document_number_counters`, one row per series and year:

```sql
INSERT INTO accounting.document_number_counters (series, year, last_number) VALUES ('INV', 2026, 1)
ON CONFLICT (series, year) DO UPDATE SET last_number = document_number_counters.last_number + 1
RETURNING last_number;
```

The statement runs inside the transaction that also inserts the document. If the document fails, the counter rolls back with it. Two documents of the same series issued at the same time wait for each other on the counter row, so no number is used twice.

The table started as `invoice_number_counters` with one row per year. The migration that added credit notes renames it and fills the new `series` column with `INV`, instead of the drop and create EF generated, which would have restarted invoice numbering at 1.

### Invoice and journal entry in one transaction

The general rule is to change one aggregate per transaction. Issuing an invoice creates two: the `Invoice` and its `JournalEntry`. Both are new, nothing else can be editing them, and an invoice without its posting would leave the books wrong. Creating them together is a deliberate exception.

### Trial balance

`GET /api/ledger/trial-balance` sums debits and credits per account. Because every journal entry is balanced when it is built, the totals are always equal.

## Discount

### One evaluation per order

`DiscountEvaluation` records the discount decided for an order: the winning coupon or promotion, the amount, or the rejection reason. It is the idempotency key for `OrderPlaced`, the audit trail that answers "why did this order get this discount", and the aggregate whose domain events are published as `DiscountAppliedV1` or `CouponRejectedV1`. Even a zero discount is an evaluation, so Ordering always gets an answer.

### Choosing the discount

`DiscountCalculator` is a domain service. It receives the order snapshot, the coupon found for the entered code, how often this customer has used it, and the active promotions, and returns one decision:

1. A coupon that was entered but cannot be used rejects the order, even if a promotion would apply. The customer asked for that coupon; silently replacing it would be surprising.
2. Otherwise the largest single discount wins. Coupons and promotions do not stack.
3. On a tie a promotion wins, so a coupon with limited uses is not spent for nothing.

The calculator only decides. The handler then calls `Coupon.Redeem`, which checks the rules again: the aggregate protects its own invariants and never trusts the caller.

### Several aggregates in one transaction

Evaluating an order changes up to three aggregates: the coupon's redemption counter, a new `CouponRedemption`, and the `DiscountEvaluation`. Like issuing an invoice, this is a deliberate exception to "one aggregate per transaction". The counter and the redemptions must never disagree, and the evaluation must be saved together with the outbox message it produces.

### Coupon limits under concurrency

Loading every redemption to check a limit would make a popular coupon too large to load. The coupon keeps a `RedemptionCount` instead.

Every message that changes the counter, a redemption or a release, first locks the coupon's row with `SELECT 1 ... FOR UPDATE` and only then loads the coupon. A second redemption or release of the same coupon waits for the first to commit and then reads its result, so the counter never goes past the limit and concurrent messages never fail. Because every use goes through the coupon row, this also protects the per-customer limit, which is counted with a query. The `xmin` row version stays as a safety net for the admin endpoints, which do not lock.

The lock is a separate statement on purpose. Loading the coupon with `FromSql(... FOR UPDATE)` misses the `xmin` system column and cannot map the optional `MinimumOrderAmount` complex type.

## Cancellation and compensation

Cancelling an order cannot roll back what other services already did; each one compensates with a new action of its own:

| Service | Compensation |
|---|---|
| Ordering | The order becomes `Cancelled`. A discount result that arrives later is ignored. |
| Discount | The order's coupon redemption is released and the coupon's counter goes down. |
| Accounting | The invoice gets a credit note for its full amount and the reversing journal entry. |

### Out-of-order messages: cancellation records

`OrderPlaced` and `OrderCancelled` travel on different queues, and so do `OrderConfirmed` and `OrderCancelled`. A cancellation can be handled before the message it should undo. A consumer that found nothing to compensate and forgot about it would then redeem a coupon or issue an invoice for an order that no longer exists.

So Discount and Accounting both record an `OrderCancellation` (a tombstone), whether or not there was anything to compensate. `OrderPlaced` and `OrderConfirmed` check for it and do nothing for a cancelled order. Each context owns its own record; nothing is shared.

| Order of arrival | Discount | Accounting |
|---|---|---|
| Placed or confirmed, then cancelled | Redeems, then releases | Invoices, then credits |
| Cancelled, then placed or confirmed | Records the cancellation, then ignores `OrderPlaced` | Records the cancellation, then ignores `OrderConfirmed` |

The cancellation record also makes `OrderCancelled` idempotent: a redelivered cancellation finds it and does nothing.

### Concurrent messages about one order: the order lock

Each service consumes its queues in parallel, so `OrderPlaced` and `OrderCancelled` for the same order can be handled at the same moment. Without coordination both could miss each other's work: the evaluation sees no cancellation, the cancellation sees no redemption, and the coupon stays redeemed.

Both handlers therefore start with `ITransactionLock.AcquireAsync(orderId)`. In PostgreSQL this is `pg_advisory_xact_lock`: the second handler waits until the first commits, then sees its result. The database releases the lock when the transaction ends, so it cannot leak, and it works across instances of the service. Accounting uses the same lock for invoicing and crediting. The order lock is always taken before the coupon row lock, so the two can never deadlock.

## Queries (CQRS)

Reads do not go through aggregates. `IOrderQueries` projects directly from the database into DTOs with `AsNoTracking`, so a read never loads or tracks the domain model. Writes always go through the aggregate, so every business rule is enforced.

Both sides use the same database. Separate read storage is not needed at this size.

## Persistence

- **One schema per service.** Ordering uses the `ordering` schema in `ordering_db`.
- **Value objects as complex types.** `Address`, `Money` and `AppliedDiscount` are mapped with EF Core complex types, stored as columns of the owning table. `AppliedDiscount` is optional; when it is `null`, all its columns are `null`.
- **Order items** are stored in `order_items`. A unique index on `(order_id, product_id)` backs the rule that a product appears only once per order.
- **Identifiers** are UUID version 7, created in the domain. They are ordered by time, so new rows are appended to the end of the primary key index and sorting by id sorts by creation time.
- **Naming** follows PostgreSQL conventions (snake_case) through `EFCore.NamingConventions`.

## Optimistic concurrency

The aggregate is the unit of consistency, so two requests must not change the same order at the same time. Each order row uses the PostgreSQL system column `xmin` as a row version. An update that finds a different version fails with `ConcurrencyConflictException`, which the API returns as `409`.

Adding or removing an item only touches `order_items`, which would bypass the version check on `orders`. `OrderingDbContext` marks the order as modified whenever one of its items changes, so the check always applies to the whole aggregate.

## Error handling

Exceptions are translated into ProblemDetails responses in one place per service, for example `OrderingExceptionHandler`. Discount follows the same mapping and returns `409` for a duplicate coupon code.

| Exception | Status |
|---|---|
| `ArgumentException`, malformed request | `400` |
| `OrderNotFoundException` | `404` |
| `ConcurrencyConflictException` | `409` |
| `DomainException` | `422` |

A business rule violation is a `422`: the request is well formed, but the domain refuses it.

## Design patterns

| Pattern | Where | Why |
|---|---|---|
| Aggregate | `Order` | One consistency boundary for an order and its items |
| Value Object | `Money`, `Address`, `AppliedDiscount`, `CouponCode`, `DiscountValue`, `ValidityPeriod` | Immutable values compared by content, validated on creation |
| Factory Method | `Order.Create`, `Money.Create` | An object cannot be created in an invalid state |
| Domain Event | `OrderPlacedDomainEvent` and others | The aggregate records what happened without knowing who reacts |
| Null Object | `AppliedDiscount.None` | "No discount" is a real value, not a `null` check |
| Repository | `IOrderRepository` | The domain and application layers do not know about EF Core |
| Unit of Work | `IUnitOfWork`, `EfCoreUnitOfWork<TDbContext>` | All changes of one use case are saved in one transaction |
| Decorator | Command handler pipeline | Logging and saving are added without changing any handler |
| CQRS | `IOrderQueries` | Reads are fast projections; writes go through business rules |
| Optimistic Concurrency | `xmin` row version | Concurrent changes to one order are detected instead of overwritten |
| Adapter | `BuildingBlocks.Messaging.RabbitMq` | Application code depends on `IEventBus`, not on RabbitMQ |
| Publish-Subscribe | Topic exchange with one queue per consumer | Publishers do not know who consumes their events |
| Transactional Outbox | `BuildingBlocks.Outbox`, used by Ordering and Discount | Events are published if and only if the change was saved |
| Idempotent Receiver | Invoice issuing, `DiscountEvaluation`, `OrderCancellation` | Duplicate messages do not create duplicate invoices, credit notes or redemptions |
| Compensating Transaction | Coupon release, `CreditNote` and reversing entry | A cancellation is undone with new actions, never by changing history |
| Tombstone | `OrderCancellation` in Discount and Accounting | A message that arrives after the cancellation it should precede is ignored |
| Pessimistic Lock | `ITransactionLock` per order, `FOR UPDATE` on the coupon row | Concurrent messages wait for each other instead of missing or overwriting each other |
| Dead Letter Channel | `.dead-letter` queues and `/admin/dead-letters` | A message that keeps failing is kept aside, inspected and replayed, without blocking others |
| Retry with Backoff | `.retry.<delay>` queues with a TTL | A temporary failure is retried later without blocking the queue |
| Inbox | `inbox_messages`, `InboxRecorder` | A redelivered message is skipped, whatever its handler does |
| Distributed Tracing | OpenTelemetry, `traceparent` through the outbox and AMQP headers | One order is one trace across every service |
| Health Endpoint Monitoring | `/health/live`, `/health/ready` | Orchestrators restart a dead service and route around one that cannot work |
| Correlation Identifier | Order id as correlation id | One order can be found in every service's logs |
| Event-Carried State Transfer | `OrderConfirmedV1` with lines and amounts | Consumers do not call back into the publisher |
| Builder | `JournalEntry.Builder` | An unbalanced journal entry cannot be built |
| Domain Service | `SalesPosting`, `DiscountCalculator` | Rules that belong to no single aggregate: posting an invoice, choosing between a coupon and promotions |
| Smart Enum | `LedgerAccount` | A fixed chart of accounts with behaviour, instead of magic strings |

### Patterns considered and not used

- **State pattern for the order status.** The transitions fit in a few guard clauses inside `Order`. Separate state classes would add types without removing complexity, and complicate persistence. It becomes worthwhile if states gain their own behaviour.
- **Generic repository.** A generic `IRepository<T>` exposes operations such as updating any entity directly, which bypasses the aggregate. Each aggregate gets its own repository with only the methods it needs.
