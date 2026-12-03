# Agent guidance: Platform modules (tier 0)

Technical capabilities with no business meaning. Every other tier may reference these projects directly.

## Commands

- `mise run test:arch` after any change here. Every module depends on this tier.
- `mise run test` before you finish. A change here can break any module.

## Rules

1. A Platform module references Platform modules only. It never knows a business term such as order or product.
2. `Platform.Kernel` references the ASP.NET Core shared framework and one package, `Microsoft.Extensions.DependencyModel`. Do not add another.
3. A Platform module is one project. Its public types are its interface, so it has no `Contracts` project.
4. Declare the tier in every project: `[assembly: ModuleTier(Tier.Platform)]`.
5. A module that registers services has one `internal sealed class <Name>Module : IModule`. A module with nothing to register has none.
6. Registration that needs a web server goes inside `if (builder is WebApplicationBuilder)`. The migration worker and the module tests build a host with no web server.
7. Do not add a module named after a kind (`Types`, `Helpers`, `Common`). Name it after its concept.

## What each module owns

| Module | Owns |
| --- | --- |
| `Kernel` | `IModule`, `ModuleTier`, `ModuleCatalog` (finds modules in a host), `Result`, `Error`, `Entity`, `AggregateRoot` |
| `Persistence` | `ModuleDbContext` (schema per module, guest entities, required data), `ReadDbContext` (app queries), `ModuleMigrator`, `IDemoData` |
| `Messaging` | The Wolverine setup, `IIntegrationEvent`, the retry policy for events, recurring job registration |
| `Scheduling` | `[RecurringJob("cron")]`, the attribute that marks a job message |
| `Http` | `IEndpoint`, `RouteConventions`, hostnames, `ProblemDetails`, permissions, antiforgery, frontends, OpenAPI documents |
| `Observability` | The link to Aspire `ServiceDefaults`, and tracing and metric names |
| `Money` | `Money` and `Currency`, mapped once as EF Core complex types |
| `Testing` | `ModuleTestHost`, the fixture of every module test project |

## Guest entities

`ModuleDbContext` maps an entity of another module as a guest: in the owner's schema, with the owner's table name and configuration classes, and outside this module's migrations. The code is in `Persistence/ModuleMapping.cs`. The proof is `CatalogInventory.Tests/GuestEntityTests.cs`. If you change the mapping, run that test and `mise run test:arch`.

## Required data

A module overrides `ModuleDbContext.SeedRequiredDataAsync` for rows that must exist in every environment, such as an admin role. EF Core calls it each time it applies the module's migrations, inside the migration lock. It runs on every deploy, so it must be safe to run twice. Demo rows are not required data. They implement `IDemoData`.
