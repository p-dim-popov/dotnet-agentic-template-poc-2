# Agent guidance: Integration modules (tier 1)

Adapters to outside systems. Each one speaks the application's language, so replacing a vendor touches one module.

## Commands

- `mise run test:arch` after a structural change.
- `dotnet test --project modules/Integration/<Module>/Integration.<Module>.Tests` for one module.
- `mise run db:migration:add <Module> <Name>` to add a migration, for example `mise run db:migration:add Identity AddLastSeen`.

## Rules

1. An Integration module references Platform modules and other Integration modules. It never references a Domain or Experience module.
2. A vendor SDK appears only in an Integration module. Domain modules never reference one.
3. The module has the same shape as a Domain module: `Integration.<Name>.Contracts`, `Integration.<Name>` and `Integration.<Name>.Tests`.
4. `Contracts` holds only records and interfaces: commands and integration events. Declare namespaces as `Integration.<Name>.Contracts`, not per folder.
5. A value type lives in the contracts of the module that owns the concept.
6. A missing secret never blocks startup. Register a development stub and log a warning.
7. An Integration module maps no endpoint, except a webhook for its vendor.

## Integration.Identity

- It owns the root account: our user id, linked to the provider and its subject id.
- It is the only code that talks to the identity provider. It uses ASP.NET Core's own cookie and OpenID Connect handlers. Do not reference a Keycloak library.
- It registers one cookie scheme and one OpenID Connect scheme per app. The names come from `Platform.Http.SessionSchemes`.
- At sign-in it handles the `RecordSignIn` command and publishes `UserSignedIn`. Each app's users module reacts to that event.
- It knows nothing of roles or permissions. Those live in each app's users module.
- Settings: `Identity:Authority`, `Identity:Clients:<App>:ClientId` (default: the app name in lower case), `Identity:Clients:<App>:ClientSecret`, `Identity:Provider` (default `oidc`).
