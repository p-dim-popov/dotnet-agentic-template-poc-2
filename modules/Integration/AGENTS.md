# Agent guidance: Integration modules (tier 1)

Adapters to outside systems. Each one speaks the application's language, so replacing a vendor touches one module. An Integration module stores nothing.

## Commands

- `mise run test:arch` after a structural change.
- `dotnet test --project tests/Hosts.Tests` runs the real sign-in through `Integration.Identity`. It needs Docker.

## Rules

1. An Integration module references Platform modules and other Integration modules. It never references a Domain or Experience module.
2. A vendor SDK appears only in an Integration module. Domain modules never reference one.
3. An Integration module is one project, in `modules/Integration/<Name>/Integration.<Name>.csproj`. Its files sit flat. Its public types are its interface, so it has no `Contracts` project.
4. It has no `DbContext`, no table and no migration. Data that an adapter seems to need belongs to a Domain module.
5. When the adapter needs a decision from a higher tier, it declares a public interface and the higher module implements it. The adapter never references that module.
6. Declare the tier: `[assembly: ModuleTier(Tier.Integration)]`.
7. A missing secret never blocks startup. Register a development stub and log a warning.
8. An Integration module maps no endpoint, except a webhook for its vendor.

## Integration.Identity

- It is the only code that talks to the identity provider. It uses ASP.NET Core's own cookie and OpenID Connect handlers. Do not reference a Keycloak library.
- It registers one cookie scheme and one OpenID Connect scheme per app. The names come from `Platform.Http.SessionSchemes`.
- It stores nothing. The root account and the session keys belong to the Domain module `Accounts`.
- At sign-in it hands an `ExternalIdentity` (provider, subject id, email, whether the email is verified, name) to the app's `IAppSignIn`. The app returns our user id. Then the adapter puts our user id, the name and the email on the principal.
- Each app registers its `IAppSignIn` as a keyed service, with the app's name as the key.
- It knows nothing of accounts, roles or permissions.
- Settings: `Identity:Authority`, `Identity:Clients:<App>:ClientId` (default: the app name in lower case), `Identity:Clients:<App>:ClientSecret`, `Identity:Provider` (default `oidc`), `Identity:RequireHttpsMetadata`.
