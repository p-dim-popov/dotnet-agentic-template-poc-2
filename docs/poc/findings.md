# Second proof of concept: findings

2 December 2026. Built from `docs/standards.md` alone, in an empty repository.

On 3 December 2026 the repository was refactored to the revised Standards tab. The last section, "Refactor to the revised standard", reports that work. Every section before it describes the repository as it was built and refers to the earlier text of the tab.

## Result

The template works as the standard describes it, on .NET 11, with no fallback used.

- **Tests:** 73 pass through `mise run test`: 45 module tests, 10 architecture tests and 18 host tests.
- **Browser, development:** both apps work through the Aspire AppHost. A Playwright run signs in through Keycloak, changes data and reads data in each app (13 steps, `docs/poc/e2e.js`).
- **Browser, deployed:** both Compose stacks pass the same run with two host instances behind a TLS proxy (`mise run smoke cloud`, `mise run smoke selfhosted`).
- **First item in "Still open":** the guest-entity convention holds with one context per module. The fallback was not needed.

The reference product is a small shop.

| Tier | Modules |
| --- | --- |
| Platform | Kernel, Persistence, Http, Messaging, Scheduling, Observability, Money, and Testing (added, see below) |
| Integration | Identity |
| Domain | Catalog (Level 1), CatalogInventory (Level 2, sibling of Catalog), Orders (Level 3), BackofficeUsers, StorefrontUsers |
| Experience | Backoffice (Blazor WebAssembly app), Storefront (React app) |

Hosts: `Cloud` (both apps) and `SelfHosted.Storefront` (one app).

## Order of work

1. Saved the Standards tab as `docs/standards.md`.
2. Proved the guest-entity convention with Catalog and CatalogInventory (`CatalogInventory.Tests/GuestEntityTests.cs`).
3. Wrote the root `AGENTS.md`, then built the rest.
4. Ran module tests, then architecture tests, then host tests. Only then started the full system.

## Results for "Still open"

| # | Item | Result |
| --- | --- | --- |
| 1 | Guest-entity convention | **Works.** Details below. |
| 2 | Build order | **Confirmed.** Module tests found 5 defects, architecture tests 1, host tests 8. The first live run then showed no application defect, only 3 Aspire wiring problems. |
| 3 | Two instances of the host | **Works** in both stacks. The browser run passes, both instances serve requests, and the scheduled job runs once per minute on one instance only. |
| 4 | Blazor hot reload through the host | **Works**, after two changes. Details below. |
| 5 | Client-generation watcher and license server as AppHost resources | Watcher: **works**. License server: not built. |
| 6 | SignalR forwarding and backplane | Not built. |
| 7 | Customer-owned domains on the cloud host | Not built. `Apps:ExtraHosts:<App>` exists for one fixed extra name per app and has no test. |
| 8 | How the two design systems stay in step | Not built. |
| 9 | Versions | Wolverine 6.67.0 and Aspire 17.0.0 run on .NET 11. Wolverine 7.0.0-rc.3 also passed a trial. TypeScript 7 fails for two tools, so the app uses 6.0.3. Node 26 works. |
| 10 | snake_case names for complex-type columns | **Yes.** `Money` gives `price_amount` and `price_currency_code` with no explicit mapping. |
| 11 | Mobile sign-in, upgrade check, push | Not built. |
| 12 | Licensing | Not built. |

### 1. Guest-entity convention

`StockItem.Product` is a normal navigation from CatalogInventory to Catalog's entity. `OrderLine.ProductId` in the Level 3 module has a database constraint and no property. Evidence, on PostgreSQL 18 and EF Core 11:

- Each module has its own context, schema, migrations folder and history table.
- The guest module's migration creates a foreign key to `catalog.products` and does not create that table.
- The guest maps to the same table and columns as the owner. A test compares the two models.
- A write to the guest from another module does not compile: constructors and setters are `internal`.
- When the owner adds a column, the owner has pending model changes and the guest module has none. A later guest migration is empty.

The convention was fiddly in four places. All four are in one file, `Platform.Persistence/ModuleMapping.cs`.

1. The standard says the table name comes from the DbSet. A guest has no DbSet, so the code reads the name of the owner's DbSet by reflection.
2. The naming plugin names a foreign key before the guest gets its table name. The code renames those constraints.
3. A configuration class that calls `ToTable("order_lines")` with no schema put the table in the wrong schema for guests and for the read-only context. A host test found this. The architecture test now checks every entity in its own context, in every guest context and in the read-only context.
4. A Level 3 module keeps its context in `<Module>.Infrastructure`, so the code looks there by name.

### 2. Build order

| Stage | Defects it found |
| --- | --- |
| Module tests | A recurring job registered late throws at startup. A child entity with a client-made id was saved as an UPDATE of zero rows. An extension method named `PublishAsync` lost to Wolverine's own generic method and published an entity as a message, with no error. `TimeProvider` was not registered. Wolverine failed to build a host with no connection string. |
| Architecture tests | The Level 3 module and Integration.Identity were in no host. |
| Host tests | Two apps shared one OpenID Connect callback path. The handler's default response mode did not fit. The guest schema defect above. Field names in validation errors differed between the two validators. Four more: pushed authorization requests, the fallback policy on unknown paths, Keycloak's Secure cookies on plain HTTP, and settings that a test host must supply before the modules register. |
| First live run | AppHost ran as Production. A Keycloak data volume kept redirect addresses with an old port. A PostgreSQL volume kept a password that was not saved. |

I broke three rules on purpose (a public setter, a class in `Contracts`, a module removed from a host). Three architecture tests failed, as they should.

### 3. Two instances

`mise run smoke cloud` starts two instances of the cloud host behind Caddy. `mise run smoke selfhosted` does the same for the customer image.

- Sessions work on either instance, because Data Protection keys are in the database.
- Wolverine registered two nodes. `ExpireStaleOrders` ran at 23:52:00 and 23:53:00 on one instance and never on the other. In the self-hosted stack it ran at 23:55:00 and 23:56:00 on one replica.
- In the self-hosted stack both replicas ran the migrator at startup with no error.
- I did not check the date of Wolverine's leader fix. Version 6.67.0 behaved correctly.

### 4. Blazor hot reload through the host

It failed at first, as in the first proof of concept. `dotnet watch` applied the change, and the browser logged "Unable to establish a connection to the browser refresh server".

- **Cause:** in .NET 11 the refresh WebSocket is `/_framework/dotnet-browser-tools/connect` on the page's own origin, so it goes through the host. The dev server answers 403 unless the `Origin` header is its own.
- **Change 1:** the host's development forwarder sets `Origin` to the dev server's origin (`Platform.Http/Frontends.cs`).
- **Change 2:** the AppHost runs the Blazor dev server with `dotnet watch`.

A Razor edit then shows in the page with no reload (`docs/poc/blazor-hr.js`). Vite hot reload through the host worked with no change (`docs/poc/hmr.js`).

### 5. Client-generation watcher

The AppHost resource `api-clients` runs `dotnet watch build` on the cloud host with its own `--artifacts-path`, so it never touches the files of the running host. An MSBuild target then runs `mise run api:clients`. A C# change regenerated the OpenAPI document and the client in 16 seconds.

One trap: `dotnet watch` reads `-p:Name=value` as `--project`. Use `--property:`.

### 9. Versions

| Tool | Version | Note |
| --- | --- | --- |
| .NET SDK | 11.0.100 | |
| Aspire | 17.0.0 | Keycloak hosting and the Npgsql EF Core client are still `17.0.0-preview.1`. |
| Wolverine | 6.67.0 | 7.0.0-rc.3 passed 30 module tests after one line was removed: `MultipleHandlerBehavior` no longer exists, because separated handlers are the only behavior. |
| EF Core, Npgsql provider, naming conventions | 11.0.0 | |
| PostgreSQL / Keycloak | 18 / 26.8 | |
| xUnit v3 / Testcontainers / ArchUnitNET | 4.0.3 / 4.17.0 / 0.13.5 | |
| Kiota CLI / runtime | 1.39.0 / 2.2.0 | The CLI targets .NET 10. With only .NET 11 installed it needs `DOTNET_ROLL_FORWARD=Major`. |
| Fetchling, PodNet.Blazor.TypedRoutes, QuickGrid | 3.0.0, 1.0.1, 11.0.0 | |
| TypeScript | 6.0.3 | 7.0.2 fails: typescript-eslint 8.74.0 refuses it, and Hey API 0.99.0 needs the JavaScript compiler API that TypeScript 7 does not ship. The app's own code compiles under 7. |
| Node | 22 here, 26.14.0 checked | Install, generate, check and build pass on Node 26 in a container. |
| Vite, React, TanStack Router / Query / Form / Table, Hey API | 8.4.0, 19.3.1, 1.170.46 / 5.108.4 / 1.33.6 / 9.3.1, 0.99.0 | |

## Where the Standards tab was wrong

1. **"The generated client method carries the same name" as the operation id.** True for Hey API. False for Kiota, which builds calls from URL paths: `api.Api.V1.Orders[id].Ship.PostAsync()`.
2. **"Each app's BFF writes its own spec at build time."** An Experience module is a class library and cannot. The cloud host's build writes one document per app and copies each to `web/apps/<app>/openapi.json`.
3. **"Kernel references the ASP.NET Core shared framework and nothing else."** The host must find "the projects it references". The compiler drops references that code does not use, so Kernel reads `deps.json` through one package, `Microsoft.Extensions.DependencyModel`.
4. **"Every module, in every tier, has the same outer shape" and "may use two things from another module: its Contracts project and its public entities."** This cannot hold for Platform modules. Their public types are what other modules use (`Result<T>`, `ModuleDbContext`). They are one project each, with no `Contracts`.
5. **Level 3: "separate Domain, Application, Infrastructure and Api projects."** Every endpoint lives in an app, so an Api project has nothing to hold. The fourth project is `Orders`, with the registration only.
6. **"`InternalsVisibleTo` names only the module's own test project."** In Level 3 the aggregate's methods must be `internal` (single writer), and the Application project calls them. `Orders.Domain` grants access to `Orders.Application`, `Orders.Infrastructure` and `Orders.Tests`.
7. **"A link to another module's entity is a normal property, such as `OrderLine.Product`."** A Level 3 Domain project cannot hold that property: it would reference the owner's project, which references EF Core. The domain keeps the id, and the Infrastructure project adds the constraint with `HasOne<Product>()`. The standard offers only "property" or "id with no constraint".
8. **The slice folder layout, as namespaces.** `Contracts/PlaceOrder/PlaceOrder.cs` and `Features/PlaceOrder/` give a namespace and a type with one name. C# then fails with CS0118. Folders stay as the standard shows them. Namespaces stop one level higher: `Orders.Contracts`, `Orders.Features`, `Backoffice.Features.Orders`.
9. **"Bit.Brouter gets a trial in the Blazor example"** and **"Bit.Brouter ... was not adopted."** The two sentences disagree. It is not used.
10. **Keycloak "starts from a committed realm file" with ports that Aspire allocates.** A Keycloak data volume makes this fail on the second start: the realm keeps the first port, and sign-in answers 500. In development Keycloak has no volume and imports the realm on every start. The pinned user ids make that safe.

## Where the Standards tab was unclear

1. **Which modules a host references.** "A host is a list of the apps", but an architecture test requires that "a host references every module its apps use". An app reaches Integration.Identity and the Level 3 `Orders` project through contracts and events only, so the host must list them. The test found both missing.
2. **"The core never depends on a sibling. When it must react, it handles the sibling's event."** The event lives in the sibling's `Contracts`. I read this as: the core may reference the sibling's `Contracts` and nothing else.
3. **Commands and events have no marker.** "The retry policy covers events only" needs one. Events implement `IIntegrationEvent` from Platform.Messaging.
4. **Where permission constants live.** They are "constants in the app's users module", and the app's endpoints use them. `Contracts` may hold only records and interfaces. They are a public static class in the module's main project, a third kind of public surface.
5. **Where the scheme names and the three `/bff` endpoints live.** The endpoints are slices in each Experience module (two copies). The scheme names are a convention in Platform.Http.
6. **"One claims transformation fills in permissions."** ASP.NET Core accepts one claims transformation per host, and each app resolves permissions from its own users module. Each Experience module loads permissions in its cookie scheme's `OnValidatePrincipal` event. The bearer half is mobile and not built.
7. **How an app's user record appears.** Integration.Identity publishes `UserSignedIn`, and each users module reacts. A new user's first request can arrive a few milliseconds before the record exists.
8. **The first admin.** The admin role and the test users exist only as demo data. A deployed stack with no demo data has no role and no way to get one. The standard needs a bootstrap rule.
9. **"Both kinds of failure come back in the same `errors: { field: [...] }` form."** ASP.NET Core's validation names a field `Sku`. The command validator gave `currency`. Both now use the JSON name.
10. **Where shared test code lives.** The fixture for module tests is an eighth Platform module, `Platform.Testing`.
11. **Every module "implements one interface from Kernel".** Kernel, Money, Scheduling and Testing have nothing to register and no module class.
12. **Deployment needs more than the standard lists.** Keycloak needs its own public name, `auth.<base domain>`. The host needs `Identity:RequireHttpsMetadata=false` to reach Keycloak inside the stack. The reverse proxy is not generated: the smoke task writes a Caddy file.
13. **"Every project under `modules/` carries the tier attribute."** Test projects do not. The test skips `*.Tests` and reads source files, because no host references `Platform.Testing`.
14. **Feature boundaries in a Blazor app.** "Project references and architecture tests" enforce them only when a module ships a `<Module>.UI` library. Inside one app assembly nothing does.
15. **A frontend folder that knows no feature.** The React app has `src/lib` with five small files. That is close to the rule against `Shared` folders.
16. **`mise run db:reset`.** The data is in a named volume, so the task stops the AppHost and removes the volume. The next start rebuilds.

## Conflicts with a library, where the library won

| Library | Conflict | What the template does |
| --- | --- | --- |
| Wolverine | A module cannot add a schedule from `Register`: the setup lambda has already run. | A job message carries `[RecurringJob("cron")]` from Platform.Scheduling. Platform.Messaging reads it. |
| Wolverine | Generated code constructs the repository, so it must be `public`. | `OrderRepository` and `ProductLookup` are public. |
| Wolverine | Its source generator adds a type to every assembly that references it, `Contracts` included. | The architecture tests skip the `JasperFx.Generated` namespace. |
| Wolverine | Release builds should use static code generation. | **Not done.** Hosts compile handlers at run time. |
| Wolverine and EF Core | `WolverineFx.RuntimeCompilation` pins Roslyn 5.0.0. EF Core's design package brings 5.9.0. Restore fails. | Ten Roslyn packages are pinned to 5.9.0 centrally. |
| EF Core | A nested complex type cannot be bound through a constructor. | `Money` and `Currency` have a private parameterless constructor. |
| EF Core | A client-made id on a child reached through a navigation is saved as an update. | `Entity.Id` carries `[DatabaseGenerated(None)]`. |
| ASP.NET Core | The fallback policy also covers requests that match no endpoint. | An unknown path answers 401 to an anonymous caller, not 404. |
| ASP.NET Core | The OpenID Connect handler uses pushed authorization requests when Keycloak offers them. | A wrong redirect address shows as 500 on `/bff/login`. |
| ASP.NET Core | .NET 11 writes OpenAPI 3.2. The default JSON options describe every number as "number or string". | The build writes 3.1. Number handling is strict. |
| ASP.NET Core | The build-time OpenAPI writer starts the whole host. | Messaging and Data Protection skip the database when no connection string exists. |
| ASP.NET Core | From .NET 10 the Web SDK makes `Program` public. Two hosts in one test project then clash. | Each host has a named marker class. |
| Blazor | `Microsoft.AspNetCore.Components.WebAssembly.DevServer` is deprecated in .NET 11 in favor of `Components.Gateway`. | DevServer is still used. It works and logs a warning. |
| Fetchling | `Fetchling.Blazor` 3.0.0 declares a framework reference that does not exist for the browser. | The app sets `DisableTransitiveFrameworkReferences`. |
| Fetchling | A mutation returns nothing and replays its last state. | Each form owns its mutation: about ten lines of wiring per form. |
| QuickGrid | A row cannot carry attributes. | Test ids sit on a cell. |
| Kiota | It also generates `Login` and `Logout` calls, which must never be used. Error bodies arrive as exceptions. | Sign-in is a navigation and sign-out a form post. One class holds the two paths. |
| Hey API | Our schema names `<Operation>Response` collide with its own. | The client has `MyOrdersResponse2`. |
| Aspire | The solution does not build without the Aspire CLI on the path (ASPIRE009). | Every build goes through mise. |
| Aspire | A project runs as Production unless the AppHost itself runs as Development. | The AppHost has a launch profile with environment variables only. |
| mise | Scaffolds use `dotnet new` templates from `templates/`. | `new:module` and `new:feature` install the template folder on each run. |

## Choices where the standard does not decide

Each one is the smaller option.

- **No Integration.Email.** One Integration module exists. The rule "a missing secret registers a development stub" has no module that needs it.
- **StorefrontUsers has one command**, `UpdateStorefrontProfile`. Role management screens exist for the Backoffice only.
- **TanStack Virtual, `Virtualize`, Blazilla and Mapperly are not used.** No screen needs them.
- **Seeding** writes each module's own tables through `IDemoData`. It does not send commands.
- **CI** is one workflow that runs four mise tasks. The check against the last release's spec is not built.
- **Scaffolds:** `new:module` and `new:feature` exist. `new:app` and `new:route` do not.

## Not built

Licensing, mobile, SignalR, public pages and the design systems, as instructed. Also: Wolverine static code generation, a saga example, customer-owned domains, the spec comparison with the last release, `new:app` and `new:route`, a herdr skill.

## Not verified in this sandbox

- **`mise install` on a clean clone.** The download hosts for the .NET SDK, mise tools from GitHub and `quay.io` are blocked here. The SDK came from the official container image, mise from npm, and the Keycloak image from Docker Hub under the `quay.io` name. The three .NET tools in `mise.toml` did install through mise.
- **The `dev` mise profile** (`gh`, `herdr`). All work ran with `MISE_ENV=ci`.
- **Safari, a trusted development certificate, the devcontainer and the GitHub workflow.** Chromium ran with certificate errors ignored.

## Size

39 projects in `App.slnx`: 31 under `modules/`, 3 under `aspire/`, 2 hosts, 2 test projects and the Blazor app.

| Module | Projects | C# lines | Test lines | Generated lines |
| --- | ---: | ---: | ---: | ---: |
| `Platform.Kernel` | 1 | 242 | 0 | 0 |
| `Platform.Persistence` | 1 | 428 | 0 | 0 |
| `Platform.Http` | 1 | 487 | 0 | 0 |
| `Platform.Messaging` | 1 | 123 | 0 | 0 |
| `Platform.Scheduling` | 1 | 17 | 0 | 0 |
| `Platform.Observability` | 1 | 35 | 0 | 0 |
| `Platform.Money` | 1 | 61 | 0 | 0 |
| `Platform.Testing` | 1 | 90 | 0 | 0 |
| `Integration.Identity` | 3 | 278 | 62 | 239 |
| `Catalog` (Level 1) | 3 | 235 | 72 | 217 |
| `CatalogInventory` (Level 2) | 3 | 371 | 278 | 436 |
| `Orders` (Level 3) | 6 | 716 | 247 | 552 |
| `BackofficeUsers` (Level 1) | 3 | 350 | 114 | 370 |
| `StorefrontUsers` (Level 1) | 3 | 264 | 82 | 370 |
| `Backoffice` (Experience) | 1 | 647 | 0 | 0 |
| `Storefront` (Experience) | 1 | 361 | 0 | 0 |
| **All modules** | **31** | **4,705** | **855** | **2,184** |

Lines are physical lines, comments and blank lines included. Generated lines are EF Core migrations. Outside the modules:

| Part | Projects | C# lines | Other |
| --- | ---: | ---: | --- |
| `aspire/` | 3 | 298 | |
| `hosts/` | 2 | 35 | |
| `tests/` | 2 | 971 | |
| Blazor app | 1 | 629 | 905 lines of Razor, 3,222 generated lines (Kiota client) |
| React app | 0 | 0 | 898 lines of TypeScript, 2,428 generated lines (Hey API client) |

The thin Platform modules of the first proof of concept are still thin: Scheduling holds one attribute, Observability one class, Money two types.

## How to check

```text
mise run test               every test
mise run api:check          OpenAPI documents and clients are current
mise run web:check          React typecheck, lint and boundaries
mise run dev                the whole system, then: node docs/poc/e2e.js dev.localhost:<port>
mise run smoke cloud        the cloud stack with two instances, in a browser
mise run smoke selfhosted   the customer stack with two replicas, in a browser
```

## Refactor to the revised standard

3 December 2026. The Standards tab was revised on 2 December. `docs/standards.md` now holds the revised text. The refactor followed a list of eight changes. Behavior changed only where items 7 and 8 ask for it.

### Result

- **Tests:** 76 pass through `mise run test`: 49 module tests, 8 architecture tests and 19 host tests. Before the refactor 73 passed (45, 10, 18). Every test ran before the first change and again after each change.
- **Smoke:** `mise run smoke cloud` passes all 13 browser steps and `mise run smoke selfhosted` passes all 6, each with two host instances behind a TLS proxy.
- **Development:** `mise run dev` starts every resource, and `docs/poc/e2e.js` passes all 13 browser steps against it. A clone that ran the earlier version must run `mise run db:reset` first, because the migrations were created again. Without it the migration worker stops with `relation "roles" already exists` and the host does not start.
- **Checks:** `mise run api:check` and `mise run web:check` pass.
- **Scaffolds:** `new:module` and `new:feature` produce the new layout. A trial module passed its own tests and the architecture tests, and was then deleted.

### What changed

| # | Change | What was done |
| --- | --- | --- |
| 1 | Module layout | Files are flat in each module's main project. Each command has `Commands/<Command>/` with the handler and the validator. No `Domain`, `Persistence` or `Features` folder remains. Namespaces are `<Module>`, `<Module>.Commands` and `<Module>.Contracts`. |
| 2 | App layout | Each Experience module uses `<Area>/Commands/<Slice>/` and `<Area>/Queries/<Slice>/`. Namespaces are `<App>.<Area>.Commands` and `<App>.<Area>.Queries`. |
| 3 | Identity and Accounts | `Integration.Identity` is one project with no context, no table and no migration. The new Domain module `Accounts` owns the root account and the Data Protection keys. |
| 4 | Orders | Three projects: `Orders.Contracts`, `Orders`, `Orders.Tests`. The layers are folders in `Orders`: `Commands/`, `Entities/` (the aggregate with its mapping and its repository) and `EventHandlers/` (the two policies). |
| 5 | Sibling modules | `Catalog` and `CatalogInventory` sit directly under `modules/Domain/`. |
| 6 | Architecture tests | The Contracts test and the Level 3 test are removed. Eight remain, the same eight that the tab lists. |
| 7 | First admin | See below. |
| 8 | User record at sign-in | See below. |

Every migration was deleted and created again, because the contexts moved to new namespaces and the account tables moved from the schema `identity` to the schema `accounts`.

Changes that follow from the list and are not named in it:

- **Contracts folders carry the command's exact name.** `AssignRoles/` became `AssignBackofficeRoles/`, and so on, in `Contracts` and in `Commands/`.
- **The `UserSignedIn` event is gone.** Item 8 replaced its only use. One module test, for the event's app filter, went with it.
- **The OpenAPI documents hold the same operations in a new order,** because the endpoint classes sort differently. The Kiota lock file changed with them. Neither generated client changed.
- **Platform code no longer knows layer projects.** `ModuleName`, the guest mapping and `db:migration:add` dropped their `.Domain`, `.Application` and `.Infrastructure` cases. The guest mapping now has three fiddly cases, not four.
- **The hosts list fewer projects.** The apps reference `Integration.Identity` and `Orders` directly now. The one module that a host must add is `Accounts`.
- **The AppHost has two new parameters,** `backoffice-first-admin` and `storefront-first-admin`, so the generated Compose files carry the setting. They exist only in a published stack. Aspire reports a parameter with an empty value as missing, and development needs none, because the demo data has an admin.

### The two "Still open" items that are now built

**First admin (item 7).**

- The admin role of each app is required data. Each users module overrides `ModuleDbContext.SeedRequiredDataAsync`, which Platform.Persistence connects to EF Core's `UseAsyncSeeding`. EF Core calls it each time the module's migrations are applied, inside the migration lock. So the role exists in every environment, two replicas cannot both insert it, and a new permission reaches the role on the next deploy.
- The first admin is the setting `<App>:FirstAdmin`, which is the environment variable `Backoffice__FirstAdmin` or `Storefront__FirstAdmin`. When a person with that email signs in, the users module gives them the admin role.
- Tests: five module tests, and one host test that starts the self-hosted host on an empty database with no demo data. The named person has every permission on the first request. Another person has none.

**User record during sign-in (item 8).**

- `Integration.Identity` declares `IAppSignIn`. Each Experience module implements it and registers it under the app's name. The adapter calls it while it handles the provider's answer, before the session cookie is written.
- The implementation sends two commands with `InvokeAsync`: `RecordSignIn` to `Accounts`, which returns our user id, and `Register<App>User` to the app's users module.
- The host test for role changes no longer waits for the record. An admin assigns a role to a user straight after that user's first sign-in.

### Where the revised Standards tab was wrong

1. **"A value type lives in the contracts of the module that owns the concept. `PaymentReference` belongs to PaymentGateway."** PaymentGateway is an Integration module, and the tab also says that an Integration module is one project with no `Contracts`.
2. **"A host ... lists its apps, and also every module those apps reach only through contracts and events, such as Identity."** With the revised layout the apps reference `Integration.Identity` directly. The module they reach only through contracts is `Accounts`.
3. **"Blazor hot reload does not yet, and stays open"** (One origin) disagrees with **"Hot reload. Vite and Blazor both work through the host"** (Settled).
4. **"The second proof of concept should confirm that Wolverine's FluentValidation middleware runs the command validator before the handler."** It did. `Catalog.Tests` has the test `The_validator_runs_before_the_handler`.
5. **"An Experience module ... has no `Persistence` folder."** No module has one any more. The rule that remains is "no DbContext".
6. **The identity diagram, read as calls.** It shows Keycloak, then Integration.Identity, then Accounts, then the users modules. Integration is tier 1 and Accounts is tier 2, so the adapter cannot call Accounts. The order is right as a flow of data. Something in a higher tier must carry it. Here that is the app.
7. **The module shape picture uses Orders with `Order.cs` flat.** Orders is the Level 3 example, and Level 3 says the aggregate gets its own folder. The picture fits a Level 1 module.

### Where the revised Standards tab was unclear

Layout:

1. **The aggregate's "own folder" in Level 3.** The tab allows three folder names: `EventHandlers/`, `Sagas/` and `Entities/`. None is named after an aggregate. I used `Entities/` for the `Order` aggregate, its configuration classes and its repository. A folder named `Order/` would also repeat the name clash that the namespace rule avoids.
2. **Where the old layers go.** The instruction said "move the layer projects into the Orders project as folders". The tab forbids a `Domain` folder and says nothing about `Application` or `Infrastructure`. I mapped the layers to the tab's own names: `Commands/`, `Entities/`, `EventHandlers/`, and flat files for the rest.
3. **When a group "clearly belongs together".** Catalog has two event handlers and CatalogInventory has three, all flat. Orders has two in `EventHandlers/`, because Level 3 asks for more folders. The tab gives no way to decide, so two people will decide differently.
4. **The namespace of a file that is not in a slice.** The tab names `Orders.Contracts`, `Orders.Commands` and `Backoffice.Orders.Commands`. Flat files use the module name (`Orders`), and the extra folders use their own name (`Orders.Entities`).
5. **An app area named like a module.** Inside `Backoffice.Orders.Commands`, the name `Orders` means `Backoffice.Orders`, not the module. A `using` line at the top of the file works. A qualified name in the code, such as `Orders.Entities.Order`, does not compile. The tab does not warn about it.
6. **Where `Migrations/` goes.** The shape picture does not show it, and it is not one of the three allowed folder names. It is `<Module>/Migrations/`, the EF Core default.
7. **An event that no command raises.** `Contracts` has "one folder per command" that holds "the command and the events that command raises". `StockReserved`, `StockReservationFailed` and `StockDepleted` are raised when CatalogInventory handles another module's event. They sit flat in `CatalogInventory.Contracts`.
8. **A command that no app sends.** "Every command has its record in `Contracts`, because the apps send it." The scheduled job `ExpireStaleOrders` is sent by the scheduler. Its record sits beside its handler in `Commands/ExpireStaleOrders/`.
9. **The `/bff` endpoints under `Commands/` and `Queries/`.** Login is a GET that starts a session and sends no command. I put Login and Logout under `Session/Commands/` and User under `Session/Queries/`.
10. **"An endpoint's operation id is the name of its slice folder."** Code cannot read a folder. The id comes from the class name without `Endpoint`. Also, a folder name is unique only inside one area and one kind, and an operation id must be unique in the whole app.
11. **Frontend folders.** Item 2 says "remove the Features folder". I applied it to the Experience modules, which is where the tab shows the app layout. The Blazor frontend still has `Features/` and the React frontend has `src/features/`, because the Frontends section speaks of frontend features and gives no folder layout.
12. **The word "feature".** The tab still says that scaffold tasks create "a new app, feature, route or module". The backend has no feature folder any more. The task is still `new:feature` and now creates a command.
13. **Where the one project of an Integration module sits, and where its tests go.** It is `modules/Integration/Identity/Integration.Identity.csproj`, like a Platform module. It has no test project. The host tests cover it through the real sign-in.

Identity:

14. **Who joins the adapter, Accounts and the users module at sign-in.** The tab says when ("during sign-in, before the session starts") and not who. The app does it, through an interface that the adapter declares. That is one more copy per app, beside the `/bff` endpoints and the permission loader.
15. **Sign-in now fails when a users module fails.** Before, the record was written from an event, and a failure was retried. The two commands also run in two transactions. A failure after the first leaves an account with no user record, and the next sign-in repairs it.
16. **"Accounts also keeps the session keys."** A Domain module now calls `AddDataProtection` and references a Data Protection package. The tab forbids a "vendor SDK" in a Domain module and does not say whether a framework package counts.
17. **"The user links to the root account by our user id."** It is an id with no database constraint, as before. Accounts shares its data, so a real link is possible now. The tab says to use one "wherever a dangling id would be a bug" and does not say whether this is such a place.
18. **Nothing checks that an Integration module stores nothing.** An Integration module with a context passes all eight architecture tests.

First admin:

19. **Whether the email must be verified.** The tab says "that person's email". An address that nobody verified proves nothing, so the rule counts only an email that the provider marks as verified (`email_verified`). This goes beyond the text. A provider that never sends the claim gives no first admin.
20. **Once, or at every sign-in.** As built, the person receives the role at every sign-in while the variable names them. If another admin removes the role, it returns at the next sign-in until the variable is cleared.
21. **Which apps.** The example is `Backoffice__FirstAdmin`. Both apps have the setting.
22. **How "each users module creates it in every environment".** The tab names no mechanism. EF Core's seeding hook runs only with `MigrateAsync`. There is no synchronous twin, so `dotnet ef database update` would fail. Nobody applies a migration by hand, so this is accepted.
23. **Whether an admin may edit the admin role.** The role is found by its name, `Admin`, and gets every permission again on each deploy. An edit made in the app is lost then.
24. **A default role for a new Storefront user.** A new user becomes a customer only when the `Customer` role exists, and that role is demo data. In a deployment with no demo data a new customer has no permission. The new host test shows it. The tab has no rule for it, and the list did not ask for one, so it is not fixed.

### Choices

- **Orders still keeps `OrderLine.ProductId` with a constraint and no property.** With one project the line could hold a `Product` property now. That would change the model, so it stays.
- **`IProductLookup` stays,** although its reason (an application layer with no EF Core) is gone. Removing it is not on the list.
- **Screenshots in `docs/poc/` are from the browser runs of this refactor.**

### Size, before and after

`App.slnx` had 39 projects and has 37. Under `modules/` there were 31 and there are 29.

| Module | Projects before | Projects after | C# lines before | C# lines after | Test lines before | Test lines after | Generated before | Generated after |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `Platform.Kernel` | 1 | 1 | 242 | 241 | 0 | 0 | 0 | 0 |
| `Platform.Persistence` | 1 | 1 | 428 | 415 | 0 | 0 | 0 | 0 |
| `Platform.Http` | 1 | 1 | 487 | 487 | 0 | 0 | 0 | 0 |
| `Platform.Messaging` | 1 | 1 | 123 | 123 | 0 | 0 | 0 | 0 |
| `Platform.Scheduling` | 1 | 1 | 17 | 17 | 0 | 0 | 0 | 0 |
| `Platform.Observability` | 1 | 1 | 35 | 35 | 0 | 0 | 0 | 0 |
| `Platform.Money` | 1 | 1 | 61 | 61 | 0 | 0 | 0 | 0 |
| `Platform.Testing` | 1 | 1 | 90 | 90 | 0 | 0 | 0 | 0 |
| `Integration.Identity` | 3 | 1 | 278 | 160 | 62 | 0 | 239 | 0 |
| `Accounts` (Level 1, new) | 0 | 3 | 0 | 139 | 0 | 51 | 0 | 239 |
| `Catalog` (Level 1) | 3 | 3 | 235 | 226 | 72 | 71 | 217 | 217 |
| `CatalogInventory` (Level 2) | 3 | 3 | 371 | 361 | 278 | 274 | 436 | 436 |
| `Orders` (Level 3) | 6 | 3 | 716 | 706 | 247 | 246 | 552 | 552 |
| `BackofficeUsers` (Level 1) | 3 | 3 | 350 | 391 | 114 | 144 | 370 | 370 |
| `StorefrontUsers` (Level 1) | 3 | 3 | 264 | 314 | 82 | 111 | 370 | 370 |
| `Backoffice` (Experience) | 1 | 1 | 647 | 671 | 0 | 0 | 0 | 0 |
| `Storefront` (Experience) | 1 | 1 | 361 | 386 | 0 | 0 | 0 | 0 |
| **All modules** | **31** | **29** | **4,705** | **4,823** | **855** | **897** | **2,184** | **2,184** |

Lines are counted as before: physical lines, with comments and blank lines. Generated lines are EF Core migrations. Outside the modules:

| Part | Projects before | Projects after | C# lines before | C# lines after |
| --- | ---: | ---: | ---: | ---: |
| `aspire/` | 3 | 3 | 298 | 306 |
| `hosts/` | 2 | 2 | 35 | 35 |
| `tests/` | 2 | 2 | 971 | 960 |

The frontends did not change. The layout changes alone removed lines: fewer `using` lines, three project files and the layer handling in Platform. The growth comes from items 7 and 8 and from the split of Identity into an adapter and `Accounts`.

### Open after this refactor

- **The Storefront dev server after a client regeneration.** The watcher regenerates both API clients each time `mise run dev` starts. On one of the two starts that I drove in a browser, Vite then kept a failed import of `src/client/@tanstack/react-query.gen` and the Storefront page stayed empty until the stack was restarted. The file was on disk. The next start worked. The refactor did not touch the watcher, the frontends or the generation tasks, and I did not check whether the earlier version does the same. It is not fixed.
- **Everything listed under "Not verified in this sandbox" above** is still not verified: `mise install` on a clean clone, the `dev` mise profile, Safari, the devcontainer and the GitHub workflow.

