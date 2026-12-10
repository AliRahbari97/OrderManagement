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

## Commands and the decorator pipeline

Every use case is a command handler implementing `ICommandHandler<TCommand>` or `ICommandHandler<TCommand, TResult>`. A handler only loads an aggregate, calls a domain method and, for new aggregates, adds it to the repository. It never saves.

Cross-cutting concerns are added with the Decorator pattern. Each handler is wrapped at registration time:

```
LoggingCommandHandlerDecorator
  -> UnitOfWorkCommandHandlerDecorator
    -> PlaceOrderCommandHandler
```

- **Logging** records the command name, duration and failures.
- **Unit of work** saves all changes after the handler succeeds, and saves nothing if it throws.

Handlers are discovered and decorated with Scrutor. A mediator library was not used: the decorators give the same pipeline in a few small classes without a dependency.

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

Exceptions are translated into ProblemDetails responses in one place, `OrderingExceptionHandler`.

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
| Value Object | `Money`, `Address`, `AppliedDiscount` | Immutable values compared by content, validated on creation |
| Factory Method | `Order.Create`, `Money.Create` | An object cannot be created in an invalid state |
| Domain Event | `OrderPlacedDomainEvent` and others | The aggregate records what happened without knowing who reacts |
| Null Object | `AppliedDiscount.None` | "No discount" is a real value, not a `null` check |
| Repository | `IOrderRepository` | The domain and application layers do not know about EF Core |
| Unit of Work | `IUnitOfWork` | All changes of one use case are saved in one transaction |
| Decorator | Command handler pipeline | Logging and saving are added without changing any handler |
| CQRS | `IOrderQueries` | Reads are fast projections; writes go through business rules |
| Optimistic Concurrency | `xmin` row version | Concurrent changes to one order are detected instead of overwritten |

### Patterns considered and not used

- **State pattern for the order status.** The transitions fit in a few guard clauses inside `Order`. Separate state classes would add types without removing complexity, and complicate persistence. It becomes worthwhile if states gain their own behaviour.
- **Generic repository.** A generic `IRepository<T>` exposes operations such as updating any entity directly, which bypasses the aggregate. Each aggregate gets its own repository with only the methods it needs.
