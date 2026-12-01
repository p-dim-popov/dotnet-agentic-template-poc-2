using Integration.Identity.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platform.Kernel;
using StorefrontUsers.Contracts;
using StorefrontUsers.Domain;
using StorefrontUsers.Features;
using StorefrontUsers.Permissions;
using StorefrontUsers.Persistence;
using Wolverine.Tracking;

namespace StorefrontUsers.Tests;

public sealed class StorefrontUsersTests(TestHost host)
{
    [Fact]
    public async Task The_first_sign_in_makes_a_customer()
    {
        await EnsureCustomerRole();
        var userId = Guid.CreateVersion7();

        await host.Host.SendMessageAndWaitAsync(new UserSignedIn(userId, "Storefront", "c@example.com", "Cleo"));

        var roles = await host.InScope(services => services.GetRequiredService<StorefrontUsersDbContext>().Users
            .Where(user => user.Id == userId)
            .SelectMany(user => user.Roles)
            .Select(assignment => assignment.Role.Name)
            .ToListAsync(TestContext.Current.CancellationToken));
        Assert.Equal([UserSignedInHandler.CustomerRole], roles);
    }

    [Fact]
    public async Task A_customer_changes_their_name_and_a_later_sign_in_keeps_it()
    {
        await EnsureCustomerRole();
        var userId = Guid.CreateVersion7();
        await host.Host.SendMessageAndWaitAsync(new UserSignedIn(userId, "Storefront", "d@example.com", "From Provider"));

        var (_, result) = await host.Host.InvokeMessageAndWaitAsync<Result>(new UpdateStorefrontProfile(userId, "Dana"));
        await host.Host.SendMessageAndWaitAsync(new UserSignedIn(userId, "Storefront", "d@example.com", "From Provider"));

        Assert.True(result!.IsSuccess);
        var name = await host.InScope(services => services.GetRequiredService<StorefrontUsersDbContext>().Users
            .Where(user => user.Id == userId)
            .Select(user => user.DisplayName)
            .SingleAsync(TestContext.Current.CancellationToken));
        Assert.Equal("Dana", name);
    }

    [Fact]
    public async Task Updating_an_unknown_user_is_refused()
    {
        var (_, result) = await host.Host.InvokeMessageAndWaitAsync<Result>(
            new UpdateStorefrontProfile(Guid.CreateVersion7(), "Nobody"));

        Assert.Equal("storefront_users.user_not_found", result!.Error!.Code);
    }

    private Task EnsureCustomerRole() => host.InScope(async services =>
    {
        var db = services.GetRequiredService<StorefrontUsersDbContext>();
        if (!await db.Roles.AnyAsync(role => role.Name == UserSignedInHandler.CustomerRole))
        {
            db.Roles.Add(new StorefrontRole(UserSignedInHandler.CustomerRole, [StorefrontPermissions.OrdersPlace]));
            await db.SaveChangesAsync();
        }
    });
}
