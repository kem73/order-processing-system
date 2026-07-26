# Contributing

## Prerequisites

- .NET 9 SDK
- Docker Desktop (for integration tests and local stack)

## Getting started

```bash
dotnet restore
docker compose up -d
dotnet run --project src/OrderProcessing.Api
```

## Branch naming

- `feature/{short-description}`
- `fix/{short-description}`
- `refactor/{short-description}`

## Commit messages

Use imperative mood, focused on *why*:

```
Add outbox retry for failed RabbitMQ publishes
Fix inventory reservation rollback on confirm failure
Refactor order commands into vertical slices
```

## Code standards

1. **Business rules** belong in the Domain layer — never in controllers or handlers.
2. **One use case per folder** under `Features/{Context}/Commands/{UseCase}/`.
3. **Command, validator, and handler** co-located in `{UseCase}Command.cs`.
4. **API contracts** in `Contracts/Requests/` — map to Application commands via `ApiCommandMapper`.
5. **No magic strings** — use `Constants/` classes for cache keys, permissions, headers.
6. **Async all the way** — pass `CancellationToken` through the call chain.
7. **Result pattern** — handlers return `Result` / `Result<T>`, controllers use `ResultExtensions`.
8. **One interface per file** under `Common/Interfaces/Repositories/` and `Services/`.
9. **One EF configuration per file** under `Persistence/Configurations/`.

## Layer boundaries

Run architecture tests before opening a PR:

```bash
dotnet test tests/OrderProcessing.ArchitectureTests
```

Rules:
- Api must not reference Domain or Persistence
- Application must not reference Infrastructure, Persistence, or Api
- Domain must not reference any outer layer

## Testing

```bash
dotnet test tests/OrderProcessing.UnitTests
dotnet test tests/OrderProcessing.IntegrationTests   # requires Docker
dotnet test tests/OrderProcessing.ArchitectureTests
```

- Unit tests: domain rules, handlers (mocked dependencies)
- Integration tests: API endpoints via Testcontainers
- Architecture tests: layer dependency enforcement via NetArchTest

## Pull request checklist

- [ ] Builds without warnings
- [ ] All test projects pass (unit, integration, architecture)
- [ ] New commands have validators in the same slice folder
- [ ] Business rules are in Domain, not Application
- [ ] API endpoints use request contracts, not Application commands directly
- [ ] No direct Api → Persistence or Api → Domain references added
