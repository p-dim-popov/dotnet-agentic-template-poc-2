using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platform.Kernel;
using StorefrontUsers.Commands;
using StorefrontUsers.Contracts;
using Wolverine.Tracking;

namespace StorefrontUsers.Tests;

public sealed class StorefrontUsersTests(TestHost host)
{
    [Fact]
    public async Task The_first_sign_in_makes_a_customer()
    {
        await EnsureCustomerRole();
        var userId = Guid.CreateVersion7();

        await host.Host.InvokeMessageAndWaitAsync(new RegisterStorefrontUser(userId, "c@example.com", true, "Cleo"));

        var roles = await host.InScope(services => services.GetRequiredService<StorefrontUsersDbContext>().Users
            .Where(user => user.Id == userId)
            .SelectMany(user => user.Roles)
            .Select(assignment => assignment.Role.Name)
            .ToListAsync(TestContext.Current.CancellationToken));
        Assert.Equal([RegisterStorefrontUserHandler.CustomerRole], roles);
    }

    [Fact]
    public async Task The_admin_role_exists_without_demo_data_and_holds_every_permission()
    {
        var admin = await host.InScope(services => services.GetRequiredService<StorefrontUsersDbContext>().Roles
            .SingleAsync(role => role.Name == StorefrontRole.Admin, TestContext.Current.CancellationToken));

        Assert.Equal(StorefrontPermissions.All.Order(StringComparer.Ordinal), admin.Permissions);
    }

    [Fact]
    public async Task The_first_admin_named_in_settings_is_a_customer_and_an_admin()
    {
        await EnsureCustomerRole();
        var userId = Guid.CreateVersion7();

        await host.Host.InvokeMessageAndWaitAsync(new RegisterStorefrontUser(userId, TestHost.FirstAdmin, true, "First"));

        var roles = await host.InScope(services => services.GetRequiredService<StorefrontUsersDbContext>().Users
            .Where(user => user.Id == userId)
            .SelectMany(user => user.Roles)
            .Select(assignment => assignment.Role.Name)
            .Order()
            .ToListAsync(TestContext.Current.CancellationToken));
        Assert.Equal([StorefrontRole.Admin, RegisterStorefrontUserHandler.CustomerRole], roles);
    }

    [Fact]
    public async Task A_customer_changes_their_name_and_a_later_sign_in_keeps_it()
    {
        await EnsureCustomerRole();
        var userId = Guid.CreateVersion7();
        await host.Host.InvokeMessageAndWaitAsync(new RegisterStorefrontUser(userId, "d@example.com", true, "From Provider"));

        var (_, result) = await host.Host.InvokeMessageAndWaitAsync<Result>(new UpdateStorefrontProfile(userId, "Dana"));
        await host.Host.InvokeMessageAndWaitAsync(new RegisterStorefrontUser(userId, "d@example.com", true, "From Provider"));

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
        if (!await db.Roles.AnyAsync(role => role.Name == RegisterStorefrontUserHandler.CustomerRole))
        {
            db.Roles.Add(new StorefrontRole(RegisterStorefrontUserHandler.CustomerRole, [StorefrontPermissions.OrdersPlace]));
            await db.SaveChangesAsync();
        }
    });
}
