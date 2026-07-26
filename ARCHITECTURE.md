# Architecture

Enterprise Order Processing System — Clean Architecture with DDD, CQRS, and event-driven integration.

## Layer dependency rules

```
┌─────────────────────────────────────────────────────────┐
│  OrderProcessing.Api          (Presentation)            │
│  Controllers · Middleware · Contracts · Mapping          │
└───────────────────────────┬─────────────────────────────┘
                            │ references
┌───────────────────────────▼─────────────────────────────┐
│  OrderProcessing.Infrastructure  (External concerns)    │
│  JWT · Redis · RabbitMQ · Hangfire · Outbox publisher   │
└───────────────────────────┬─────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────┐
│  OrderProcessing.Persistence     (Data access)          │
│  EF Core · Repositories · Migrations · Configurations    │
└───────────────────────────┬─────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────┐
│  OrderProcessing.Application     (Use cases)            │
│  Features · Behaviors · Specifications · EventHandlers  │
└───────────────────────────┬─────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────┐
│  OrderProcessing.Domain          (Business logic)       │
│  Aggregates · Value Objects · Domain Events · Rules     │
└───────────────────────────┬─────────────────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────┐
│  OrderProcessing.SharedKernel    (Primitives)           │
│  Entity · Result · Specification · ValueObject base     │
└─────────────────────────────────────────────────────────┘
```

**Rules (enforced by `OrderProcessing.ArchitectureTests`):**

| Layer | May reference | Must NOT reference |
|-------|---------------|-------------------|
| Domain | SharedKernel | Application, Persistence, Infrastructure, Api |
| Application | Domain, SharedKernel | Persistence, Infrastructure, Api |
| Persistence | Application, Domain | Infrastructure, Api |
| Infrastructure | Application, Persistence | Api |
| Api | Application, Infrastructure | Domain, Persistence (direct) |

## Vertical slice structure

Each use case lives in its own folder under `Features/{BoundedContext}/Commands/{UseCase}/`:

```
Features/Orders/Commands/CreateOrder/
└── CreateOrderCommand.cs    # record + validator + handler
```

## CQRS flow

```
HTTP Request
  → Controller (Contracts/Requests → Application command via ApiCommandMapper)
  → MediatR pipeline (Validation → Logging)
  → Handler (orchestration only — no business rules)
  → Domain aggregate (business rules)
  → Repository (persistence)
  → DomainEventDispatcher → Outbox + in-process handlers
  → ResultExtensions → ApiResponse<T>
```

## Key patterns

| Pattern | Location | Purpose |
|---------|----------|---------|
| Aggregate Root | Domain | Encapsulation (`Order`, `Product`, `InventoryItem`) |
| Value Object | Domain | Type-safe primitives (`Money`, `Email`, `ProductSku`) |
| Result | SharedKernel | Explicit success/failure without exceptions |
| Specification | Application + Persistence | Composable query predicates |
| Outbox | Persistence + Infrastructure | Reliable event delivery |
| Unit of Work | Persistence | Transaction boundaries |
| ApiCommandMapper | Api | Decouples HTTP contracts from Application commands |

## Bounded contexts

- **Identity** — Users, JWT, refresh tokens, roles, permissions
- **Catalog** — Products, SKUs, images, search
- **Inventory** — Stock levels, reservations, optimistic concurrency
- **Orders** — Order lifecycle state machine
- **Payments** — Payment processing, refunds

## Event flow

```
Domain raises event
  → Handler dispatches via IDomainEventDispatcher
  → Outbox table (PostgreSQL, JSONB)
  → Hangfire job publishes to RabbitMQ
  → Consumers persist to integration_event_logs + log
  → In-process MediatR handlers (Application layer)
```

## Composition root

- `Program.cs` registers `AddApplication()` + `AddInfrastructure()` (which includes `AddPersistence()`)
- Database migration/seeding via `IDatabaseInitializer` in Persistence, invoked from Infrastructure hosting extension
- Api layer has zero direct references to Persistence or Domain
