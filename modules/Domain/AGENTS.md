# Agent guidance: Domain modules (tier 2)

Business capabilities. A module owns its data and its vocabulary.

## Commands

- `mise run new:module <Name>` scaffolds a Level 1 module that passes the checks.
- `mise run new:feature <Module> <Name>` scaffolds a command: record, handler, validator and test.
- `mise run db:migration:add <Module> <Name>` adds a migration to one module. It lands in `<Module>/Migrations`. Never edit an applied migration.
- `dotnet test --project modules/Domain/<Module>/<Module>.Tests` runs one module's tests. They need Docker.
- `mise run test:arch` after any structural change.

## Shape

Every Domain module is three projects in one folder, directly under `modules/Domain/`.

```text
modules/Domain/Catalog/
├─ Catalog.Contracts/           commands and integration events, as records
│  └─ CreateProduct/
│     ├─ CreateProduct.cs       the command
│     └─ ProductCreated.cs      the event
├─ Catalog/
│  ├─ Commands/
│  │  └─ CreateProduct/         CreateProductHandler.cs, CreateProductValidator.cs
│  ├─ Product.cs                entities sit flat
│  ├─ CatalogErrors.cs
│  ├─ CatalogDbContext.cs
│  ├─ CatalogDemoData.cs
│  ├─ StockDepletedHandler.cs   an event handler sits flat
│  ├─ CatalogModule.cs          registration
│  └─ Migrations/               written by the migration task
└─ Catalog.Tests/
```

1. `Commands/` always exists. It has one folder per command, named like the command. The folder holds the handler and the validator.
2. Every other file starts flat: entities, configuration classes, errors, the context, demo data, event handlers and the module class.
3. Add a folder only when a group of files clearly belongs together. Use these names only: `EventHandlers/`, `Sagas/`, `Entities/`. `Orders` shows two of them.
4. Do not create a `Domain`, `Persistence` or `Features` folder.
5. In `Contracts`, a command has a folder named like the command. The folder holds the command and the events that command raises. An event that no command raises sits flat in `Contracts`.

## Namespaces

A namespace stops one level above the command folder. A namespace named like a command breaks the build with CS0118.

| File | Namespace |
| --- | --- |
| Any file in `<Module>.Contracts` | `<Module>.Contracts` |
| A flat file in `<Module>` | `<Module>` |
| A file under `Commands/<Command>/` | `<Module>.Commands` |
| A file under `Entities/` or `EventHandlers/` | `<Module>.Entities`, `<Module>.EventHandlers` |

## Rules

1. Reference Platform, Integration and other Domain modules only. Never reference an Experience module.
2. Use another Domain module through its `Contracts` project and, for reads and links, its public entities. Never use its handlers, context or services.
3. Project references never form a cycle. Two modules that react to each other do so through events in their `Contracts` projects.
4. `Contracts` holds records: commands and integration events. An event implements `IIntegrationEvent`. A command implements nothing. Every command has its record there, because the apps send it.
5. A Domain module maps no endpoint. Endpoints and queries live in the apps under `modules/Experience`.
6. A handler class is `public`, its name ends in `Handler`, and its method is named `Handle`. Wolverine skips an internal handler without an error. A validator is `public` too.
7. A command handler returns `Result` or `Result<T>`. An expected failure is an `Error` with a code of the form `<module>.<snake_case_error>`. Do not throw for an expected failure.
8. Wolverine saves the changes and stores the published events in one transaction. Do not call `SaveChangesAsync` in a handler. Publish with `await bus.PublishAsync(new SomethingHappened(...))`.
9. Every handler is idempotent. An event can arrive twice.
10. A policy is an event handler that returns a command. Wolverine sends the returned command on.
11. A validator holds business rules only. Length, range and format checks sit on the request in the app. A command with no business rule has no validator file.
12. A scheduled job is a message with `[RecurringJob("cron")]` and a normal handler. The message sits beside its handler under `Commands/`, because no app sends it.

## Entities

1. Derive from `Entity` or `AggregateRoot`. The id is made in the constructor.
2. Constructors, setters and state-changing methods are `internal` or `private`. Only the owning module writes its data.
3. Map with conventions first, then attributes on the entity (`[MaxLength]`, `[Index]`). Use a configuration class beside the entity only for what attributes cannot say.
4. Link to another module's entity with a normal property, such as `StockItem.Product`. The base context maps it as a guest and keeps it out of your migrations. A module uses entities only from modules it already depends on.
5. Each module has one context that derives from `ModuleDbContext`, and its own schema, migrations and history table. Do not override `OnModelCreating`.
6. Demo data implements `IDemoData`, writes only this module's tables, and is safe to run twice.
7. Rows that must exist in every environment are required data. Override `SeedRequiredDataAsync` in the module's context. It runs on every deploy, so make it safe to run twice.

## Complexity levels

Every module starts at Level 1. Move up only when the symptom shows. Every level has the same three projects.

| Level | Structure | Move up when |
| --- | --- | --- |
| 1 (`Catalog`, `Accounts`, the users modules) | One small handler per command. EF Core used directly. No repositories. | The same business `if` appears in several handlers. |
| 2 (`CatalogInventory`) | A small aggregate with explicit transitions and internal domain events. | Five or more use cases change one aggregate with interacting rules. |
| 3 (`Orders`) | More folders inside the module: the aggregate with its repository in `Entities/`, the policies in `EventHandlers/`. See `Orders/AGENTS.md`. | |

## Sibling modules

A big domain splits into sibling modules, such as `Catalog` and `CatalogInventory`.

- The core module owns the main entity. A sibling owns its own tables and depends on the core.
- The core never references a sibling's code. When it must react, it references the sibling's `Contracts` and handles its event.
- The family shares a name prefix. Each sibling sits beside the core, directly under `modules/Domain/`. There is no family folder.
- Split when the data separates, not when the file count grows.

## Accounts

`Accounts` owns the root account: our user id, linked to the identity provider and its subject id. It also keeps the Data Protection keys that protect the session cookies.

- `RecordSignIn` returns our user id for a provider and a subject id. It creates the account on the first sign-in.
- `Accounts` knows nothing of apps, roles or permissions.
- A host must reference the `Accounts` project. The apps reference only `Accounts.Contracts`.

## Users modules

Each app has a users module, such as `BackofficeUsers`. It owns the app's user, its roles and its permission constants. A user's id is our user id from `Accounts`.

- A permission is a constant named `area:action` in `<App>Users/<App>Permissions.cs`. Add it to the `All` list.
- A role is a row with a name and a list of permissions.
- The admin role is required data. The context writes it in every environment, with every permission of the app. A new permission reaches the admin role on the next deploy.
- The app sends `Register<App>User` during sign-in, before the session starts. The handler keeps the user record, so the first request of a new user already finds it.
- The first admin is named in the setting `<App>:FirstAdmin`, which is the environment variable `<App>__FirstAdmin`. When a person with that email signs in, and the identity provider says the email is verified, the handler gives them the admin role. After that, admins grant roles inside the app.
- Other Domain modules never see roles or permissions.
