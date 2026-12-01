# Agent guidance: Domain modules (tier 2)

Business capabilities. A module owns its data and its vocabulary.

## Commands

- `mise run new:module <Name>` scaffolds a Level 1 module that passes the checks.
- `mise run new:feature <Module> <Name>` scaffolds a command slice: record, handler, validator and test.
- `mise run db:migration:add <Module> <Name>` adds a migration to one module. Never edit an applied migration.
- `dotnet test --project modules/Domain/<path>/<Module>.Tests` runs one module's tests. They need Docker.
- `mise run test:arch` after any structural change.

## Shape

```text
modules/Domain/Catalog/Catalog/
├─ Catalog.Contracts/           commands and integration events, as records
│  └─ CreateProduct/
│     ├─ CreateProduct.cs       the command
│     └─ ProductCreated.cs      the event
├─ Catalog/
│  ├─ Features/CreateProduct/   CreateProductHandler.cs, CreateProductValidator.cs
│  ├─ Domain/                   entities, errors
│  ├─ Persistence/              the context, demo data, Migrations/
│  └─ CatalogModule.cs          registration
└─ Catalog.Tests/
```

## Rules

1. Reference Platform, Integration and other Domain modules only. Never reference an Experience module.
2. Use another module through its `Contracts` project and, for reads and links, its public entities. Never use its handlers, context or services.
3. Project references never form a cycle. Two modules that react to each other do so through events in their `Contracts` projects.
4. `Contracts` holds only records and interfaces. An event implements `IIntegrationEvent`. A command implements nothing.
5. Folders group files. They are not namespaces. Declare `namespace <Module>.Contracts;` in every contracts file and `namespace <Module>.Features;` in every handler file. A namespace named like a command breaks the build with CS0118.
6. A Domain module maps no endpoint. Endpoints and queries live in the apps under `modules/Experience`.
7. A handler class is `public`, its name ends in `Handler`, and its method is named `Handle`. Wolverine skips an internal handler without an error. A validator is `public` too.
8. A command handler returns `Result` or `Result<T>`. An expected failure is an `Error` with a code of the form `<module>.<snake_case_error>`. Do not throw for an expected failure.
9. Wolverine saves the changes and stores the published events in one transaction. Do not call `SaveChangesAsync` in a handler. Publish with `await bus.PublishAsync(new SomethingHappened(...))`.
10. Every handler is idempotent. An event can arrive twice.
11. A policy is an event handler that returns a command. Wolverine sends the returned command on.
12. A validator holds business rules only. Length, range and format checks sit on the request in the app. A command with no business rule has no validator file.
13. A scheduled job is a message with `[RecurringJob("cron")]` and a normal handler.

## Entities

1. Derive from `Entity` or `AggregateRoot`. The id is made in the constructor.
2. Constructors, setters and state-changing methods are `internal` or `private`. Only the owning module writes its data.
3. Map with conventions first, then attributes on the entity (`[MaxLength]`, `[Index]`). Use a configuration class beside the entity only for what attributes cannot say.
4. Link to another module's entity with a normal property, such as `StockItem.Product`. The base context maps it as a guest and keeps it out of your migrations. A module uses entities only from modules it already depends on.
5. Each module has one context that derives from `ModuleDbContext`, and its own schema, migrations and history table. Do not override `OnModelCreating`.
6. Demo data implements `IDemoData`, writes only this module's tables, and is safe to run twice.

## Complexity levels

Every module starts at Level 1. Move up only when the symptom shows.

| Level | Structure | Move up when |
| --- | --- | --- |
| 1 (`Catalog`, the users modules) | One project. One small handler per command. EF Core used directly. No repositories. | The same business `if` appears in several handlers. |
| 2 (`CatalogInventory`) | A small aggregate with explicit transitions and internal domain events. | Five or more use cases change one aggregate with interacting rules. |
| 3 (`Orders`) | Separate Domain, Application and Infrastructure projects. See `Orders/AGENTS.md`. | |

## Sibling modules

A big domain splits into sibling modules, such as `Catalog` and `CatalogInventory` in the folder `Catalog/`.

- The core module owns the main entity. A sibling owns its own tables and depends on the core.
- The core never references a sibling's code. When it must react, it references the sibling's `Contracts` and handles its event.
- The family shares a name prefix and a folder. The folder holds no code.
- Split when the data separates, not when the file count grows.

## Users modules

Each app has a users module, such as `BackofficeUsers`. It owns the app's user, its roles and its permission constants.

- A permission is a constant named `area:action` in `<App>Users/Permissions/<App>Permissions.cs`. Add it to the `All` list.
- A role is a row with a name and a list of permissions.
- Other Domain modules never see roles or permissions.
