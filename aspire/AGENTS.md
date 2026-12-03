# Agent guidance: Aspire

The AppHost is the one place that describes what runs. Nothing starts by hand or from a side script.

## Commands

- `mise run dev` starts PostgreSQL, Keycloak, the migration worker, the cloud host and both frontend dev servers. The Aspire CLI must be on the path, so always go through mise.
- `mise exec -- aspire describe --format json` lists the running resources with their state and URLs.
- `mise exec -- aspire logs <resource>` shows one resource's log. Resources: `cloud`, `migrations`, `keycloak`, `postgres`, `backoffice-web`, `storefront-web`.
- `mise exec -- aspire stop` stops everything.
- `mise run publish:cloud` and `mise run publish:selfhosted` write the Compose files of each stack to `deploy/`.
- `mise run db:reset` drops the local database volumes.

## Rules

1. Every process the system needs is a resource in `AppHost/AppHost.cs`. Each resource waits for the ones it depends on.
2. No port appears in source. Aspire allocates ports and hands each process its URLs and connection strings.
3. A .NET project is added by path with `AddDotnetProject`. Pass the environment name to each project, or it runs as Production.
4. The apps are reached at `https://<app>.dev.localhost:<port>`. The port is in the output of `aspire describe`.
5. `MigrationWorker` applies every module's migrations in dependency order and, in development, writes the demo data. Nobody applies a migration by hand. In the cloud stack no host instance migrates. The self-hosted host migrates itself at startup.
6. `ServiceDefaults` is Aspire's own template file. Modules reach it through `Platform.Observability`, not directly.
7. `AppHost/keycloak/app-realm.json` pins the id of each test user. Do not change the ids. Test users: `ada`, `sam`, `carol`. The password is the user name.
8. `aspire agent init` writes hooks into user-level settings. A person runs it once by hand. No task calls it.
9. A deployment names the first admin of each app by email, in the parameters `backoffice-first-admin` and `storefront-first-admin`. They reach the hosts as `Backoffice__FirstAdmin` and `Storefront__FirstAdmin`. That person receives the admin role when they sign in. The parameters exist only in a published stack. Development has none, because the demo data has an admin and Aspire reports a parameter with an empty value as missing.
10. The admin role of each app is required data. It is written in every environment when the migrations are applied, with or without demo data.
