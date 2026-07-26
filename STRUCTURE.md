# Project Structure

Senior/staff-grade layout following Clean Architecture + Vertical Slice CQRS.

```
order-proccessing-azm/
├── .editorconfig
├── Directory.Build.props
├── Directory.Packages.props          # Central NuGet version management
├── ARCHITECTURE.md
├── CONTRIBUTING.md
├── STRUCTURE.md
├── OrderProcessing.sln
│
├── src/
│   ├── OrderProcessing.Api/
│   │   ├── Constants/
│   │   ├── Contracts/
│   │   │   ├── Requests/{Auth,Orders,Products,Inventory,Payments}/
│   │   │   └── Responses/ApiResponse.cs
│   │   ├── Controllers/v1/
│   │   ├── Extensions/               # DI, pipeline, ResultExtensions
│   │   ├── Mapping/ApiCommandMapper.cs
│   │   ├── Infrastructure/
│   │   ├── Middleware/
│   │   └── Program.cs
│   │
│   ├── OrderProcessing.Application/
│   │   ├── Common/
│   │   │   ├── Behaviors/
│   │   │   ├── Exceptions/
│   │   │   ├── Extensions/           # DomainResultExtensions
│   │   │   ├── Interfaces/
│   │   │   │   ├── Repositories/     # One interface per file
│   │   │   │   └── Services/         # One interface per file
│   │   │   ├── Models/
│   │   │   └── Notifications/
│   │   ├── Constants/
│   │   ├── Features/                 # Vertical slices
│   │   │   ├── Auth/Commands/{Register,Login,...}/
│   │   │   ├── Orders/Commands/{CreateOrder,SubmitOrder,...}/
│   │   │   ├── Products/Commands/{CreateProduct,...}/
│   │   │   ├── Inventory/Commands/{ReserveStock,...}/
│   │   │   └── Payments/Commands/{ProcessPayment,...}/
│   │   ├── Mapping/                  # Mapster profiles
│   │   └── Specifications/
│   │
│   ├── OrderProcessing.Domain/
│   │   ├── Entities/{Identity,Orders,Products,...}/
│   │   ├── Enums/                    # One enum per file
│   │   ├── Events/{Orders,Payments,Inventory}/
│   │   ├── Exceptions/               # One exception per file
│   │   └── ValueObjects/
│   │
│   ├── OrderProcessing.Persistence/
│   │   ├── Configurations/           # One EF config per entity
│   │   ├── Entities/                 # Persistence-only models
│   │   ├── Repositories/
│   │   ├── Interceptors/
│   │   ├── Migrations/
│   │   └── DatabaseInitializer.cs
│   │
│   └── OrderProcessing.Infrastructure/
│       ├── Caching/
│       ├── Events/
│       ├── Hosting/                  # DB init extensions
│       ├── Identity/                 # One service per file
│       ├── Messaging/
│       │   └── Consumers/
│       └── Payments/
│
└── tests/
    ├── OrderProcessing.ArchitectureTests/   # NetArchTest layer rules
    ├── OrderProcessing.UnitTests/
    │   ├── Domain/
    │   └── Features/
    └── OrderProcessing.IntegrationTests/
        ├── Fixtures/
        └── TestSupport/
```

## Conventions

| Rule | Example |
|------|---------|
| One use case per folder | `Features/Orders/Commands/CreateOrder/CreateOrderCommand.cs` |
| Command + validator + handler in same file | `CreateOrderCommand.cs` |
| One middleware per file | `CorrelationIdMiddleware.cs` |
| One repository interface per file | `IOrderRepository.cs` |
| One EF configuration per file | `OrderConfiguration.cs` |
| API requests ≠ Application commands | `CreateProductRequest` → `CreateProductCommand` via `ApiCommandMapper` |
| Controllers use `ResultExtensions` | `.ToActionResult(this)` |
| No Api → Persistence or Api → Domain | Enforced by architecture tests |

## Dependency direction

```
Api → Application, Infrastructure
Infrastructure → Application, Persistence
Persistence → Application, Domain
Application → Domain, SharedKernel
Domain → SharedKernel
```

See [ARCHITECTURE.md](./ARCHITECTURE.md) for full design documentation.
