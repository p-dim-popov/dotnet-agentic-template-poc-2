using Backoffice.Web;
using Backoffice.Web.Api;
using Backoffice.Web.Features.Auth;
using Backoffice.Web.Features.Catalog;
using Backoffice.Web.Features.Orders;
using Backoffice.Web.Features.Users;
using Fetchling.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The app and its backend share one origin, so the API base is the page's own address.
builder.Services.AddBackofficeApi(builder.HostEnvironment.BaseAddress);

// Queries, their cache and the mutations that invalidate them.
builder.Services.AddFetchling();

// .NET's built-in validation. The form models carry [ValidatableType].
builder.Services.AddValidation();

// One class per feature owns that feature's queries and mutations.
builder.Services.AddSingleton<AuthData>();
builder.Services.AddSingleton<CatalogData>();
builder.Services.AddSingleton<OrdersData>();
builder.Services.AddSingleton<UsersData>();

await builder.Build().RunAsync();
