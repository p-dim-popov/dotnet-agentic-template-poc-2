# Agent guidance: Experience modules (tier 3)

One module per app. It is the app's backend for frontend (BFF): its endpoints and its screen-shaped queries. It stores nothing.

## Commands

- `mise run api:generate` after you add or change an endpoint, request or response. It rewrites `web/apps/<app>/openapi.json` and both API clients. Commit the result.
- `dotnet test --project tests/Hosts.Tests` runs the apps in a real host with a real sign-in.
- `mise run test:arch` after any structural change.

## Shape

```text
modules/Experience/Backoffice/
├─ BackofficeModule.cs
├─ BackofficeSignIn.cs                  the app's part of sign-in
├─ PermissionLoader.cs                  loads the user's permissions on each request
├─ Session/                             the /bff endpoints
│  ├─ Commands/Login, Logout
│  └─ Queries/User
└─ Orders/                              an area of the app
   ├─ Commands/
   │  └─ ShipOrder/                     the endpoint for a command
   │     └─ ShipOrderEndpoint.cs
   └─ Queries/
      └─ OrderDetails/                  a query, the whole slice
         ├─ OrderDetailsEndpoint.cs
         ├─ OrderDetailsQuery.cs
         └─ OrderDetailsResponse.cs
```

1. An area is a folder at the root of the module. It has `Commands/` and `Queries/`, and each holds one folder per endpoint.
2. An endpoint that changes something goes under `Commands/`. An endpoint that only reads goes under `Queries/`.
3. Do not create a `Features` folder. Files that serve the whole app, such as the module class, sit flat at the root.
4. A namespace stops one level above the slice folder: `Backoffice.Orders.Commands`, `Backoffice.Orders.Queries`. Flat files use `Backoffice`.

## Rules

1. An app never references another app. It has no `DbContext`, no `Persistence` folder and no table. A table that seems to belong to an app belongs to its users module.
2. One file per endpoint: an `internal sealed class <Slice>Endpoint : IEndpoint` with a static `Map` method. The app finds it by itself. Edit nothing else.
3. Map a relative path on `routes.Api` or `routes.Bff`. Never write `/api/v1` or `/bff` in an endpoint.
4. The OpenAPI operation id is the name of the slice folder. The code takes it from the class name without `Endpoint`, so keep the two the same, and unique in the app.
5. Every endpoint behind sign-in calls `.RequireAuthorization(<App>Permissions.<Constant>)`. Never check a role. A public endpoint calls `.AllowAnonymous()`. An endpoint with neither is closed.
6. Return typed results: `Results<Ok<T>, ProblemHttpResult>`. Declare each other response with `.ProducesProblem(status)` and `.ProducesValidationProblem()`, so the OpenAPI document is complete.
7. A command endpoint checks who may call, sends the command with `IMessageBus.InvokeAsync<Result<T>>` and shapes the reply. It holds no business rule. Map a failure with `result.Error.ToProblem()`.
8. A difference between apps is a permission check in the endpoint or an option on the command. Never copy a handler.
9. A query serves one screen. It reads through `ReadDbContext`, projects straight into the response type, and may join the public entities of any module. It never returns an entity.
10. The caller's id comes from `user.UserId()`. Never take a user id from the request body for the caller's own data.
11. Shape rules sit on the request as attributes: `[property: Required, StringLength(40)]`. Business rules sit in the command's validator in the owning module. Do not repeat one in the other.
12. Request and response types live in the slice that owns the endpoint. They never pile up in a shared folder.
13. To read a module's entities, reference its main project. To send its commands, reference its `Contracts` project.

## Sign-in

- `<App>SignIn` implements `IAppSignIn` from `Integration.Identity`. The module registers it as a keyed service, with the app's name as the key.
- It runs during sign-in, before the session starts. It sends `RecordSignIn` to `Accounts` and gets our user id. Then it sends `Register<App>User` to the app's users module. The first request of a new user already finds the user record.
- It holds no rule. Who becomes an admin is decided in the users module.
- `PermissionLoader` runs on each request, in the cookie scheme's `OnValidatePrincipal` event. A role change applies at once.
