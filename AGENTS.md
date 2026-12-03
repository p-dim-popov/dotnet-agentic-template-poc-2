# Agent guidance: the whole repository

A modular monolith in .NET. One host process, many modules, four tiers.
The full standard is in `docs/standards.md`. This file states the rules you need. Do not look rules up by number.

## Commands

Run every command as a mise task. People, agents and CI use the same names.
The Aspire CLI comes from mise, and the solution does not build without it. Run `dotnet` through `mise exec --` or a mise task.

| Task | What it does |
| --- | --- |
| `mise run dev` | Starts PostgreSQL, Keycloak, the migration worker, the host, both frontend dev servers and the API client watcher through the Aspire AppHost |
| `mise run build` | Builds the solution |
| `mise run test` | Runs every test: module, architecture and host tests |
| `mise run test:modules` | Runs module tests only |
| `mise run test:arch` | Runs the architecture tests only. They take seconds. Run them after every structural change. |
| `mise run api:generate` | Writes each app's OpenAPI document and regenerates both API clients |
| `mise run api:check` | Fails when a committed OpenAPI document or client is stale |
| `mise run web:check` | Typecheck and lint for the React app, boundaries included |
| `mise run db:migration:add <Module> <Name>` | Adds a migration to one module |
| `mise run db:reset` | Drops the local database. The next `mise run dev` rebuilds it from zero. |
| `mise run new:module <Name>` | Scaffolds a Level 1 Domain module that passes the checks |
| `mise run new:feature <Module> <Name>` | Scaffolds a command: record, handler, validator, test |
| `mise run publish:cloud` | Generates the Compose files of the cloud stack into `deploy/cloud` |
| `mise run publish:selfhosted` | Generates the Compose files of the self-hosted stack into `deploy/selfhosted` |
| `mise run smoke <cloud\|selfhosted>` | Publishes a stack, runs it with two host instances behind a TLS proxy, and drives it in a browser |
| `mise run sln` | Rewrites `App.slnx` from the project files on disk. Run it after you add or remove a project. |
| `mise run hooks` | Enables the pre-commit hook for this clone |

Tests need Docker. Module tests start PostgreSQL in a container. Host tests also start Keycloak.
After a change, run `mise run test:arch` and the tests of the module you changed. Before you finish, run `mise run test`.

While `mise run dev` runs:

- The apps are at `https://backoffice.dev.localhost:<port>` and `https://storefront.dev.localhost:<port>`. Get the port from `mise exec -- aspire describe --format json`.
- Test users are `ada`, `sam` and `carol`. The password is the user name.
- Hot reload works for both frontends through the host. The API clients regenerate when backend code changes.

## Layout

```text
aspire/      AppHost (starts everything), ServiceDefaults, MigrationWorker
hosts/       Cloud (every app), SelfHosted.Storefront (one app). A host is a list of project references.
modules/     Platform (tier 0), Integration (tier 1), Domain (tier 2), Experience (tier 3)
web/apps/    backoffice (Blazor WebAssembly), storefront (React)
templates/   dotnet new templates behind the new:* tasks
tests/       Architecture.Tests, Hosts.Tests
deploy/      generated Compose files. Not committed.
docs/        standards.md (the full standard), poc/findings.md (what the proof of concept found)
```

## Rules that apply everywhere

1. **Every piece of code has an owning module.** Do not create a `Shared`, `Common` or `Utils` folder or project.
2. **Name a module after its concept**, never after its kind. `Platform.Money` is right. `Platform.Types` is wrong.
3. **Dependencies point down.** A module may reference its own tier or a lower one. Tiers: Platform 0, Integration 1, Domain 2, Experience 3. Do not add a tier.
4. **Use a Domain module through two things only:** its `<Module>.Contracts` project, and its public entities for reads. Never call into another module's handlers, context or services. A Platform or Integration module is one project, and its public types are what you use.
5. **Only the owner writes its data.** Entity setters, constructors and state-changing methods are `internal`. To change another module's data, send its command or react to its event.
6. **A type is `internal`** unless a library or another module needs it. Wolverine needs handler classes and the types in their signatures to be `public`.
7. **Every project under `modules/` declares its tier** with `[assembly: ModuleTier(Tier.X)]`. The tests read the attribute, not the folder.
8. **Writes are commands in the module that owns the data.** The command record sits in `<Module>.Contracts/<Command>/`. The handler and its validator sit in `<Module>/Commands/<Command>/`. Every other file of a module starts flat, beside the module class.
9. **Reads are queries in the app that shows them.** Every HTTP endpoint lives in an Experience module, under `<Area>/Commands/<Slice>/` or `<Area>/Queries/<Slice>/`. Domain modules map no endpoints.
10. **One folder per use case.** A module has one folder per command, and an app has one folder per endpoint. Slices never reference each other. Tolerate duplication until the third copy. There is no `Features`, `Domain` or `Persistence` folder.
11. **Endpoints require a permission**, never a role: `RequireAuthorization("orders:cancel")`. Endpoints are closed by default.
12. **Expected failures return `Result<T>`** with an `Error` whose code is `<module>.<snake_case_error>`. Do not throw for an expected failure.
13. **No hand-rolled bus, mediator, outbox or mapper.** Wolverine carries commands and events. Copy values by hand in the slice.
14. **Never edit generated files:** migrations already applied, `openapi.json`, and the `client` folders under `web/apps/`. Change the source and regenerate.
15. **Every command is a mise task.** If you need a new command, add a task. Do not add a side script.

## Where the other guidance is

Read the file for the folder you work in. Each one states its rules in full.

| File | Covers |
| --- | --- |
| `modules/Platform/AGENTS.md` | Tier 0: technical capabilities |
| `modules/Integration/AGENTS.md` | Tier 1: adapters to outside systems. They store nothing. |
| `modules/Domain/AGENTS.md` | Tier 2: module shape, commands, entities, migrations, complexity levels, accounts and users |
| `modules/Domain/Orders/AGENTS.md` | The Level 3 module and its folders |
| `modules/Experience/AGENTS.md` | Tier 3: endpoints, queries, permissions, sign-in, the BFF |
| `web/apps/backoffice/AGENTS.md` | The Blazor app |
| `web/apps/storefront/AGENTS.md` | The React app |
| `aspire/AGENTS.md` | The AppHost, the migration worker, deployment, the first admin |
