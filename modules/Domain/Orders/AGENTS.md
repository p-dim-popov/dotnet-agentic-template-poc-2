# Agent guidance: Orders, the Level 3 module

Orders has many rules that interact across its use cases, so it has a full domain layer in separate projects.

## Commands

- `dotnet test --project modules/Domain/Orders/Orders.Tests` runs the aggregate tests and the handler tests.
- `mise run db:migration:add Orders <Name>` adds a migration. It lands in `Orders.Infrastructure/Persistence/Migrations`.
- `mise run test:arch` after any structural change.

## Projects

| Project | Holds | May reference |
| --- | --- | --- |
| `Orders.Contracts` | Commands and integration events, as records | Platform |
| `Orders.Domain` | The `Order` aggregate, its lines, its errors, domain events, `IOrderRepository` | `Platform.Kernel`, `Platform.Money`. No EF Core. |
| `Orders.Application` | One handler per use case under `Features/`, validators, `IProductLookup` | Domain, Contracts, other modules' Contracts |
| `Orders.Infrastructure` | `OrdersDbContext`, Fluent API configuration classes, `OrderRepository`, `ProductLookup`, migrations | Domain, Application, `Platform.Persistence`, other modules' entities |
| `Orders` | `OrdersModule`, the registration | Application, Infrastructure |

## Rules

1. Every rule about an order's life is a method on `Order`. A handler loads the aggregate, calls one method and publishes the events. A handler holds no business `if`.
2. Aggregate methods are `internal`. `Orders.Domain` grants `InternalsVisibleTo` to `Orders.Application`, `Orders.Infrastructure` and `Orders.Tests` only.
3. `Orders.Domain` carries no mapping attribute and never references EF Core. Map every entity in a configuration class in `Orders.Infrastructure/Persistence`.
4. The domain keeps another module's id, not its entity: `OrderLine.ProductId`. The configuration class adds the database constraint with `HasOne<Product>().WithMany().HasForeignKey(...)`.
5. A repository exists for the aggregate only. Queries for screens live in the apps and read through `ReadDbContext`.
6. The aggregate raises domain events from `OrderEvents`. `OrderEventPublisher` turns them into integration events. Add a case there for every new domain event.
7. `OrderRepository` and `ProductLookup` are `public`, because Wolverine's generated code constructs them.
8. Every transition is idempotent: repeating it returns success and raises no event.
9. Declare namespaces as `Orders.Contracts`, `Orders.Domain`, `Orders.Application.Features`, not per slice folder.
10. A host must reference the `Orders` project. The apps reference only `Orders.Contracts` and `Orders.Domain`.
