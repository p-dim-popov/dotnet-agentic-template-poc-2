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
├─ Permissions/PermissionLoader.cs      loads the user's permissions on each request
└─ Features/
   ├─ Session/Login, Logout, User       the /bff endpoints
   └─ Orders/
      ├─ ShipOrder/                     the endpoint for a command
      │  └─ ShipOrderEndpoint.cs
      └─ OrderDetails/                  a query, the whole slice
         ├─ OrderDetailsEndpoint.cs
         ├─ OrderDetailsQuery.cs
         └─ OrderDetailsResponse.cs
```

## Rules

1. An app never references another app. It has no `DbContext`, no `Persistence` folder and no table. A table that seems to belong to an app belongs to its users module.
2. One file per endpoint: an `internal sealed class <Slice>Endpoint : IEndpoint` with a static `Map` method. The app finds it by itself. Edit nothing else.
3. Map a relative path on `routes.Api` or `routes.Bff`. Never write `/api/v1` or `/bff` in an endpoint.
4. The class name without `Endpoint` is the OpenAPI operation id. Keep it the same as the slice folder, and unique in the app.
5. Every endpoint behind sign-in calls `.RequireAuthorization(<App>Permissions.<Constant>)`. Never check a role. A public endpoint calls `.AllowAnonymous()`. An endpoint with neither is closed.
6. Return typed results: `Results<Ok<T>, ProblemHttpResult>`. Declare each other response with `.ProducesProblem(status)` and `.ProducesValidationProblem()`, so the OpenAPI document is complete.
7. A command endpoint checks who may call, sends the command with `IMessageBus.InvokeAsync<Result<T>>` and shapes the reply. It holds no business rule. Map a failure with `result.Error.ToProblem()`.
8. A difference between apps is a permission check in the endpoint or an option on the command. Never copy a handler.
9. A query serves one screen. It reads through `ReadDbContext`, projects straight into the response type, and may join the public entities of any module. It never returns an entity.
10. The caller's id comes from `user.UserId()`. Never take a user id from the request body for the caller's own data.
11. Shape rules sit on the request as attributes: `[property: Required, StringLength(40)]`. Business rules sit in the command's validator in the owning module. Do not repeat one in the other.
12. Request and response types live in the slice that owns the endpoint. They never pile up in a shared folder.
13. Declare namespaces per area: `Backoffice.Features.Orders`. Do not add the slice folder to the namespace.
14. To read a module's entities, reference its main project (`Orders.Domain` for the Level 3 module). To send its commands, reference its `Contracts` project.
