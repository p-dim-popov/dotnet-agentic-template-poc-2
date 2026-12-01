# Agent guidance: the backoffice app

A standalone Blazor WebAssembly app, client only. The .NET host serves it on the same origin as its API.
This file states every rule for this folder. Do not look rules up elsewhere.

## Commands

Run every command from the repository root.

| Command | What it does |
| --- | --- |
| `dotnet build web/apps/backoffice` | Builds the app. A warning fails the build. |
| `mise run dev` | Starts everything. Open the app through the host, at `https://backoffice.dev.localhost:<host port>`. |
| `dotnet run --project web/apps/backoffice` | Starts only this app's dev server, on `http://localhost:5180`. There is no API behind it, so the app shows its sign-in screen. |
| `mise run api:generate` | Writes `openapi.json` from the backend and regenerates `Client/`. |
| `dotnet publish web/apps/backoffice -c Release -o <dir>` | Writes the files the host serves in production to `<dir>/wwwroot`. |

To regenerate only this app's client, run Kiota with exactly these options:

```sh
MISE_ENV=ci DOTNET_ROLL_FORWARD=Major mise exec -- kiota generate --language CSharp \
  --openapi web/apps/backoffice/openapi.json --output web/apps/backoffice/Client \
  --class-name BackofficeApi --namespace-name Backoffice.Web.Client \
  --exclude-backward-compatible --clean-output
```

After a backend endpoint changes: regenerate the client, then build. The build shows every call that no longer fits.
After a change to a screen: build, then open the screen through the host.

## Layout

```text
Program.cs         Registers the API client, Fetchling, validation and one data class per feature
App.razor          Asks who the user is. Shows the router when signed in, the sign-in screen when not.
Api/               The API client set-up, the antiforgery header, and how a failed call is shown
Layout/            The header with the navigation, and the not-found page
Features/Auth/     The signed-in user, the permission strings, sign-in and sign-out
Features/Catalog/  Products: list, new product, change price, receive stock
Features/Orders/   Orders: list, details, ship, cancel
Features/Users/    Users and their roles, roles and their permissions, new role
Client/            The generated API client. Never edit it.
openapi.json       The API contract, written by the backend build. Never edit it.
wwwroot/           index.html and css/app.css
```

## Rules

1. **A screen lives in its feature folder.** A feature folder holds its pages, its components, its form models and one `<Feature>Data` class. Do not create a `Shared`, `Common` or `Utils` folder.
2. **A feature does not use another feature's components or data class.** Three things in `Features/Auth` are for every feature: `SignedInUser`, `Permissions` and `AuthData.UserKey`. `Api/` is for every feature. Only `App.razor` and `Layout/` name the pages of several features.
3. **Build every link from the page's generated route.** Write `OrdersPage.PageUri` or `OrderDetailsPage.PageUri(orderId)`. A route is written as a string in one place only: the `@page` line of its page. Declare a route with `@page`, because the generator does not read `@attribute [Route]`. Name a page component `<Name>Page`.
4. **Never edit `Client/` or `openapi.json`.** Change the backend endpoint and regenerate.
5. **Call the API through the generated client only.** Inject `BackofficeApi`. Do not write an API URL. Do not inject or create an `HttpClient`. `Api/ApiRegistration.cs` is the one place that builds one.
6. **Put every API call in the feature's `<Feature>Data` class.** A `.razor` file calls no API. Kiota names a call after the URL path, not after the operation id: `api.Api.V1.Products.GetAsync()`, `api.Api.V1.Orders[orderId].Ship.PostAsync()`. Write the operation id in the doc comment of the query or mutation.
7. **Sign-in and sign-out are not API calls.** Sign-in is a browser navigation to `AuthNavigation.LoginPath` with `forceLoad`. Sign-out is a real form post to `AuthNavigation.LogoutPath`. These two constants are the only URLs in app code. Do not use the generated `Bff.Login` and `Bff.Logout` calls. Never start sign-in without a click, or the app can loop.
8. **Read data with a Fetchling query.** Create a query once, in the data class. Start it with `SetArgs` in the page. Show it with `<Transition>`, which keeps the old rows on screen during a refetch. Do not load data by hand in `OnInitializedAsync`.
9. **Change data with a Fetchling mutation.** A method on the data class makes a new mutation for each component that asks. The component subscribes to its `State`, and disposes the subscription and the mutation in `Dispose`. A mutation names the query keys it makes stale, with `InvalidateKeys` or with `OnSuccess`. Do not refetch by hand.
10. **Permission strings only hide controls. The backend enforces.** Take the user as `[CascadingParameter] SignedInUser User` and ask `User.Can(Permissions.OrdersShip)`. Hide a control the user may not use. Hide a navigation link when the user cannot read that area. Use the constants in `Permissions.cs`, spelled as the backend spells them. Never check a role.
11. **Do not add the antiforgery header in a screen.** `Api/AntiforgeryHandler.cs` adds `X-XSRF-TOKEN` to every mutating request of the API client. It reads the value from the `XSRF-TOKEN` cookie. The sign-out form sends the same value in the hidden field `__RequestVerificationToken`.
12. **A form is an `EditForm` with `<DataAnnotationsValidator />`.** Its model is a class in a `.cs` file with `[ValidatableType]`. Do not add FluentValidation or Blazilla.
13. **A form model mirrors the backend's rules. The rule itself lives in the backend.** Copy lengths, ranges and patterns from `openapi.json`, so the user sees a mistake early. When the backend rule changes, change the model too.
14. **Show the backend's answer when it refuses.** Put `<ApiError Error="..." />` in the form. It shows the `title` of the ProblemDetails and the messages of the `errors` map. Do not write your own text for a refusal.
15. **Keep the submit button still.** Put a field's `<ValidationMessage>` beside its input, in a `field-messages` element, or below the button. A message that appears above the button moves it away from the pointer, and the click is lost.
16. **A table is a `QuickGrid` with `Theme="plain"`.** Use `Virtualize` only for a long list. QuickGrid cannot put an attribute on a row, so put the row's `data-testid` on an element in the first cell.
17. **Keep every `data-testid`.** The end-to-end tests find controls by these names. Give a new control a new name. Do not rename one.
18. **Write plain CSS in `wwwroot/css/app.css`.** No UI kit, no design system, no CSS framework.
19. **Write no port and no proxy configuration.** The app calls its own origin. The only port is the default in `Properties/launchSettings.json`. Aspire sets the real one.
20. **A type is `internal`, except a type used as a component parameter.** Razor components are public, so the compiler demands that their parameter types are public too.
