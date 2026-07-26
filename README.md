# Enterprise Order Processing System

Production-oriented backend for order lifecycle management, built with **.NET 9**, **ASP.NET Core Web API**, and **PostgreSQL**. The system demonstrates senior-level backend engineering: Clean Architecture, Domain-Driven Design, CQRS, event-driven integration, and operational patterns used in real enterprise products.

> This is **not a CRUD demo**. Business rules live in the domain layer; the API orchestrates use cases through MediatR handlers with no fat controllers or anemic models.

**Related documentation:** [Architecture](./ARCHITECTURE.md) · [Project Structure](./STRUCTURE.md) · [Production Guide](./PRODUCTION.md) · [Contributing](./CONTRIBUTING.md)

---

## Table of Contents

- [Capabilities](#capabilities)
- [Tech Stack](#tech-stack)
- [Architecture](#architecture)
- [Project Structure](#project-structure)
- [Domain Model](#domain-model)
- [Getting Started](#getting-started)
- [Configuration](#configuration)
- [Authentication & Authorization](#authentication--authorization)
- [API Reference](#api-reference)
- [Background Jobs & Messaging](#background-jobs--messaging)
- [Testing](#testing)
- [Design Decisions](#design-decisions)
- [Trade-offs & Future Work](#trade-offs--future-work)
- [License](#license)

---

## Capabilities

| Module | Highlights |
|--------|------------|
| **Identity** | JWT access tokens, refresh tokens, token revocation (Redis), password hashing, role- and claim-based authorization |
| **Catalog** | Product CRUD, SKU uniqueness, images, archive rules, full-text search, pagination, filtering, sorting, Redis cache |
| **Inventory** | Stock levels, reserve/release/adjust, audit history, optimistic concurrency (row versioning), race-condition protection |
| **Orders** | Rich `Order` aggregate with state machine, item management, inventory reservation on confirm, domain events |
| **Payments** | Process, refund, history, idempotency keys, amount validation against order total |
| **Integration** | Outbox pattern → Hangfire → RabbitMQ; Redis caching; Serilog + Seq; health probes |

---

## Tech Stack

| Category | Technologies |
|----------|--------------|
| Runtime | .NET 9, C#, ASP.NET Core Web API |
| Data | PostgreSQL 16, EF Core 9 (Fluent API, migrations, interceptors, compiled queries) |
| Application | MediatR, FluentValidation, Mapster, Specification pattern, Result pattern |
| Caching & Messaging | Redis, RabbitMQ |
| Background processing | Hangfire |
| Observability | Serilog, Seq, correlation IDs, health checks |
| Testing | xUnit, Moq, FluentAssertions, Testcontainers, NetArchTest |
| Deployment | Docker, Docker Compose |

---

## Architecture

The solution follows **Clean Architecture** with strict layer boundaries enforced by architecture tests.

```mermaid
flowchart TB
    subgraph Presentation
        API[ASP.NET Core API]
    end

    subgraph Application
        CQRS[MediatR CQRS]
        VAL[FluentValidation Pipeline]
        MAP[Mapster Mapping]
    end

    subgraph Domain
        AGG[Aggregates & Value Objects]
        DE[Domain Events]
    end

    subgraph Infrastructure
        REDIS[Redis Cache]
        RMQ[RabbitMQ]
        HF[Hangfire Jobs]
        JWT[JWT & Identity]
    end

    subgraph Persistence
        EF[EF Core + PostgreSQL]
        OUT[Outbox Table JSONB]
    end

    API --> CQRS
    CQRS --> AGG
    AGG --> DE
    DE --> OUT
    OUT --> HF
    HF --> RMQ
    CQRS --> EF
    CQRS --> REDIS
```

### Layer responsibilities

| Layer | Project | Responsibility |
|-------|---------|----------------|
| Presentation | `OrderProcessing.Api` | REST endpoints, middleware, API contracts, Swagger, versioning |
| Application | `OrderProcessing.Application` | CQRS handlers, validators, specifications, application services |
| Domain | `OrderProcessing.Domain` | Aggregates, value objects, domain events, business invariants |
| Persistence | `OrderProcessing.Persistence` | EF Core, repositories, unit of work, migrations, outbox storage |
| Infrastructure | `OrderProcessing.Infrastructure` | JWT, Redis, RabbitMQ, Hangfire, payment gateway, health checks |
| Shared kernel | `OrderProcessing.SharedKernel` | Result pattern, entity base types, specification base |

### Request flow

```
HTTP Request
  → Controller (API contract → Application command via ApiCommandMapper)
  → MediatR pipeline (Validation → Logging)
  → Handler (orchestration only)
  → Domain aggregate (business rules)
  → Repository + Unit of Work
  → Domain event dispatcher → Outbox + in-process handlers
  → ResultExtensions → ApiResponse<T> or ProblemDetails
```

See [ARCHITECTURE.md](./ARCHITECTURE.md) for dependency rules, bounded contexts, and event flow details.

---

## Project Structure

```
order-proccessing-azm/
├── src/
│   ├── OrderProcessing.Api/              # REST API, middleware, contracts
│   ├── OrderProcessing.Application/      # CQRS vertical slices, validators
│   ├── OrderProcessing.Domain/           # Aggregates, value objects, events
│   ├── OrderProcessing.Infrastructure/   # Redis, RabbitMQ, Hangfire, JWT
│   ├── OrderProcessing.Persistence/      # EF Core, repositories, migrations
│   └── OrderProcessing.SharedKernel/     # Result, Entity, ValueObject base
├── tests/
│   ├── OrderProcessing.UnitTests/        # Domain rules & handler tests
│   ├── OrderProcessing.IntegrationTests/ # API tests with Testcontainers
│   └── OrderProcessing.ArchitectureTests/  # Layer dependency enforcement
├── docker-compose.yml
├── Dockerfile
├── scripts/                              # SQL init scripts, schema reference
└── OrderProcessing.sln
```

Use cases are organized as **vertical slices** under `Features/{Context}/Commands/{UseCase}/`. See [STRUCTURE.md](./STRUCTURE.md) for conventions and naming rules.

---

## Domain Model

### Order state machine

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Pending: Submit
    Pending --> Confirmed: Confirm
    Confirmed --> Paid: Pay
    Paid --> Packed: Pack
    Packed --> Shipped: Ship
    Shipped --> Delivered: Deliver
    Draft --> Cancelled: Cancel
    Pending --> Cancelled: Cancel
    Confirmed --> Cancelled: Cancel
    Paid --> Refunded: Refund
```

### Entity relationships

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : has
    USERS ||--o{ ORDERS : places
    PRODUCTS ||--|| INVENTORY_ITEMS : has
    INVENTORY_ITEMS ||--o{ INVENTORY_HISTORY : tracks
    PRODUCTS ||--o{ ORDER_ITEMS : referenced_in
    ORDERS ||--o{ ORDER_ITEMS : contains
    ORDERS ||--o{ PAYMENTS : has
    PAYMENTS ||--o{ PAYMENT_HISTORY : tracks
    OUTBOX_MESSAGES }o--|| DOMAIN_EVENTS : stores
```

### Key business rules

- **Products:** SKU must be unique; price cannot be negative; archived products cannot be ordered.
- **Inventory:** Stock never goes negative; reserved quantity cannot exceed available stock; every change is audited.
- **Orders:** Cannot confirm an empty order; paid orders cannot be modified; unpaid orders cannot ship; delivered orders cannot cancel.
- **Payments:** Amount must match order total; idempotent processing via `idempotencyKey`; refunds only for paid orders.

### Value objects

`Money`, `Email`, `Address`, `OrderNumber`, `ProductSku`, `PhoneNumber`, `Quantity`, and `Percentage` encapsulate invariants at the type level instead of using raw primitives everywhere.

---

## Getting Started

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (recommended)

### Option 1 — Docker Compose (recommended)

Starts the API, PostgreSQL, Redis, RabbitMQ, and Seq with one command.

```bash
git clone <repository-url>
cd order-proccessing-azm
docker compose up -d --build
```

| Service | URL |
|---------|-----|
| API + Swagger | http://localhost:8080/swagger |
| Health (ready) | http://localhost:8080/health/ready |
| Hangfire dashboard | http://localhost:8080/hangfire |
| RabbitMQ management | http://localhost:15672 (guest / guest) |
| Seq logs | http://localhost:5341 |

Database migrations and seed data run automatically on startup.

### Option 2 — Local development

Run infrastructure in Docker and the API locally:

```bash
docker compose up -d postgres redis rabbitmq seq

dotnet restore
dotnet run --project src/OrderProcessing.Api
```

Apply migrations manually when needed:

```bash
dotnet ef database update \
  --project src/OrderProcessing.Persistence \
  --startup-project src/OrderProcessing.Api
```

### Seed users (development)

| Email | Password | Role |
|-------|----------|------|
| admin@orderprocessing.com | Admin@12345 | Admin |
| warehouse@orderprocessing.com | Warehouse@12345 | WarehouseManager |
| customer@orderprocessing.com | Customer@12345 | Customer |
| support@orderprocessing.com | Support@12345 | SupportAgent |

---

## Configuration

Key settings in `appsettings.json` (override via environment variables in production):

| Setting | Description |
|---------|-------------|
| `ConnectionStrings:DefaultConnection` | PostgreSQL connection string |
| `ConnectionStrings:Redis` | Redis connection string |
| `Jwt:Secret` | Signing key (minimum 32 characters) |
| `Jwt:Issuer` / `Jwt:Audience` | Token validation |
| `RabbitMq:Host` / `Port` / `Username` / `Password` | Message broker |
| `PaymentGateway:Provider` | `Simulated` (dev) or `Deterministic` (prod) |
| `Cors:AllowAnyOrigin` | Must be `false` in production |

Production deployment, secrets management, and health probe configuration are documented in [PRODUCTION.md](./PRODUCTION.md).

---

## Authentication & Authorization

### Token flow

1. `POST /auth/login` — returns JWT access token + refresh token.
2. Include `Authorization: Bearer <token>` on protected endpoints.
3. `POST /auth/refresh` — rotate tokens before expiry.
4. `POST /auth/logout` — revokes refresh token and blacklists JWT JTI in Redis.

### Roles

| Role | Typical access |
|------|----------------|
| **Admin** | Full system access, user management, product administration |
| **WarehouseManager** | Inventory operations, pack/ship/deliver orders |
| **Customer** | Create and manage own orders, process payments |
| **SupportAgent** | View orders, process refunds |

### Authorization policies

| Policy | Requirement |
|--------|-------------|
| `AdminOnly` | Admin role |
| `Customer` | Customer or Admin role |
| `CanManageInventory` | `inventory:manage` permission claim |
| `CanProcessRefunds` | `payments:refund` permission claim |

Public registration (`POST /auth/register`) always creates a **Customer** account. Other roles are assigned via `POST /auth/users` (Admin only).

---

## API Reference

**Base URL:** `/api/v1`

**Success responses** use a consistent wrapper:

```json
{
  "success": true,
  "data": { },
  "message": null,
  "errors": null
}
```

**Error responses** return [RFC 7807](https://datatracker.ietf.org/doc/html/rfc7807) `ProblemDetails` with appropriate HTTP status codes.

### Auth

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| GET | `/auth/me` | Bearer | Current authenticated user |
| POST | `/auth/register` | Anonymous | Register as Customer |
| POST | `/auth/users` | Admin | Create user with assigned role |
| POST | `/auth/login` | Anonymous | Login; returns JWT + refresh token |
| POST | `/auth/refresh` | Anonymous | Refresh access token |
| POST | `/auth/logout` | Bearer | Revoke tokens |

### Products

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| GET | `/products` | Anonymous | Search, filter, paginate, sort |
| GET | `/products/{id}` | Anonymous | Get product by ID (cached) |
| POST | `/products` | Admin | Create product |
| PUT | `/products/{id}` | Admin | Update product |
| POST | `/products/{id}/archive` | Admin | Archive product |
| POST | `/products/{id}/images` | Admin | Add product image |

### Inventory

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| GET | `/inventory/{productId}` | Bearer | Current stock for product |
| GET | `/inventory/{id}/history` | CanManageInventory | Stock change history |
| POST | `/inventory/adjust` | CanManageInventory | Manual stock adjustment |
| POST | `/inventory/reserve` | CanManageInventory | Reserve stock |
| POST | `/inventory/release` | CanManageInventory | Release reserved stock |

### Orders

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | `/orders` | Customer | Create draft order |
| GET | `/orders/{id}` | Bearer | Get order by ID |
| GET | `/orders` | Bearer | Search orders (scoped to own orders for customers) |
| POST | `/orders/{id}/items` | Customer | Add line item |
| DELETE | `/orders/{id}/items/{productId}` | Customer | Remove line item |
| PUT | `/orders/{id}/items/{productId}/quantity` | Customer | Update item quantity |
| POST | `/orders/{id}/submit` | Customer | Submit draft → Pending |
| POST | `/orders/{id}/confirm` | Customer | Confirm order + reserve inventory |
| POST | `/orders/{id}/cancel` | Customer | Cancel order |
| POST | `/orders/{id}/pack` | CanManageInventory | Mark order as packed |
| POST | `/orders/{id}/ship` | CanManageInventory | Ship order |
| POST | `/orders/{id}/deliver` | CanManageInventory | Mark as delivered |

### Payments

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | `/payments/process` | Customer | Process payment (supports `idempotencyKey`) |
| POST | `/payments/refund` | CanProcessRefunds | Refund a paid order |
| GET | `/payments/order/{orderId}` | Bearer | Get payment for order |
| GET | `/payments/order/{orderId}/history` | Bearer | Payment status history |

### Typical order lifecycle

```mermaid
sequenceDiagram
    participant C as Customer
    participant API as API
    participant O as Order Aggregate
    participant I as Inventory
    participant OB as Outbox
    participant RMQ as RabbitMQ

    C->>API: POST /orders
    API->>O: Create (Draft)

    C->>API: POST /orders/{id}/items
    API->>O: AddItem()

    C->>API: POST /orders/{id}/submit
    API->>O: Submit() → Pending

    C->>API: POST /orders/{id}/confirm
    API->>O: Confirm()
    API->>I: ReserveStock (per item)
    O-->>OB: OrderConfirmedEvent

    C->>API: POST /payments/process
    API->>O: MarkAsPaid()
    O-->>OB: OrderPaidEvent

    Note over OB,RMQ: Hangfire publishes outbox on schedule
    OB->>RMQ: Publish domain events
```

---

## Background Jobs & Messaging

### Hangfire jobs

| Job | Purpose |
|-----|---------|
| Publish outbox events | Delivers domain events from PostgreSQL outbox to RabbitMQ |
| Retry failed messages | Re-processes failed outbox entries |
| Generate daily sales report | Aggregates order/payment metrics |
| Clean expired tokens | Removes revoked refresh tokens |

### RabbitMQ consumers

| Consumer | Handles |
|----------|---------|
| Notification | Order and payment lifecycle events |
| Analytics | Business metrics events |
| Audit | Compliance and audit trail events |

Domain events are persisted to the **outbox table** (PostgreSQL JSONB) within the same transaction as the aggregate change, guaranteeing reliable at-least-once delivery without dual-write problems.

### Redis caching

Product and inventory reads are cached with prefix-based invalidation after writes.

---

## Testing

```bash
# All tests
dotnet test OrderProcessing.sln

# Unit tests — domain rules and handler logic
dotnet test tests/OrderProcessing.UnitTests

# Architecture tests — layer dependency rules (NetArchTest)
dotnet test tests/OrderProcessing.ArchitectureTests

# Integration tests — requires Docker (Testcontainers)
dotnet test tests/OrderProcessing.IntegrationTests
```

| Project | Focus |
|---------|-------|
| **UnitTests** | Order aggregate invariants, payment rules, handler behavior |
| **ArchitectureTests** | Clean Architecture boundary enforcement |
| **IntegrationTests** | Health checks, auth flows, order lifecycle via HTTP |

---

## Design Decisions

| Decision | Rationale |
|----------|-----------|
| **Rich domain model** | Business invariants enforced inside aggregates, not in controllers or services |
| **CQRS via MediatR** | Clear separation of reads and writes; each command has a dedicated FluentValidation validator |
| **Vertical slices** | Features organized by capability (`Orders/Commands/CreateOrder/`) rather than technical folders |
| **Outbox pattern** | Atomic persistence + event publishing; avoids lost events on failure |
| **Result pattern** | Explicit success/failure in handlers without exception-driven control flow |
| **Value objects** | Type-safe primitives (`Money`, `ProductSku`) prevent invalid states at compile time |
| **Optimistic concurrency** | Row versioning on inventory prevents lost updates under concurrent reservations |
| **ApiCommandMapper** | API request DTOs stay decoupled from Application commands |
| **Startup validation** | Fail fast on misconfiguration (JWT secret, payment provider, CORS) before accepting traffic |

---

## Trade-offs & Future Work

### Current trade-offs

| Area | Choice | Note |
|------|--------|------|
| Payment gateway | Simulated (dev) / Deterministic (prod) | Real Stripe or Adyen integration is a planned extension |
| Cache invalidation | Redis key prefix scan | Production scale may prefer cache tags or pub/sub invalidation |
| Outbox publisher | Hangfire polling | High-throughput systems may prefer dedicated workers (MassTransit, custom pollers) |
| Messaging consumers | Persist + structured log | Real email/SMS/push notifications not yet wired |
| Database | Single PostgreSQL instance | Modular monolith; microservices would split bounded contexts |

### Planned improvements

- [ ] Stripe / Adyen payment provider with webhooks
- [ ] Saga pattern for distributed compensation across order, inventory, and payment
- [ ] Read models / projections for optimized order search
- [ ] OpenTelemetry distributed tracing
- [ ] Expanded integration test coverage per module
- [ ] Multi-tenant support
- [ ] Event sourcing for order audit trail
- [ ] Kubernetes Helm charts

---

## License

MIT
