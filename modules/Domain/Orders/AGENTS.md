# Agent guidance: Orders, the Level 3 module

Orders has many rules that interact across its use cases. It has the same three projects as every Domain module, with more folders inside the `Orders` project.

## Commands

- `dotnet test --project modules/Domain/Orders/Orders.Tests` runs the aggregate tests and the handler tests.
- `mise run db:migration:add Orders <Name>` adds a migration. It lands in `Orders/Migrations`.
- `mise run test:arch` after any structural change.

## Layout

```text
modules/Domain/Orders/
├─ Orders.Contracts/            commands and integration events, one folder per command
├─ Orders/
│  ├─ Commands/<Command>/       one handler per command, and its validator
│  ├─ Entities/                 the Order aggregate: Order, OrderLine, OrderStatus, OrderEvents,
│  │                            the configuration classes, IOrderRepository, OrderRepository
│  ├─ EventHandlers/            the policies that answer stock events with a command
│  ├─ OrderErrors.cs
│  ├─ OrderEventPublisher.cs    turns domain events into integration events
│  ├─ IProductLookup.cs, ProductLookup.cs
│  ├─ OrdersDbContext.cs
│  ├─ OrdersModule.cs
│  └─ Migrations/
└─ Orders.Tests/
```

Namespaces follow the folders: `Orders`, `Orders.Commands`, `Orders.Entities`, `Orders.EventHandlers`. The command folder is never part of a namespace.

## Rules

1. Every rule about an order's life is a method on `Order`. A handler loads the aggregate, calls one method and publishes the events. A handler holds no business `if`.
2. Aggregate methods are `internal`. Only this project and `Orders.Tests` can call them.
3. The aggregate hides its state, so it carries no mapping attribute. Map it in the configuration classes beside it in `Entities/`.
4. The aggregate keeps another module's id, not its entity: `OrderLine.ProductId`. The configuration class adds the database constraint with `HasOne<Product>().WithMany().HasForeignKey(...)`.
5. A repository exists for the aggregate only. Handlers use `IOrderRepository` and never the context. Queries for screens live in the apps and read through `ReadDbContext`.
6. The aggregate raises domain events from `OrderEvents`. `OrderEventPublisher` turns them into integration events. Add a case there for every new domain event.
7. `OrderRepository` and `ProductLookup` are `public`, because Wolverine's generated code constructs them.
8. Every transition is idempotent: repeating it returns success and raises no event.
9. An event handler that answers with a command is a policy. It sits in `EventHandlers/` and returns the command.
