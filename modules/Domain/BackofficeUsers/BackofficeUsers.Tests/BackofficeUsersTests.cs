using BackofficeUsers.Contracts;
using BackofficeUsers.Permissions;
using BackofficeUsers.Persistence;
using FluentValidation;
using Integration.Identity.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platform.Kernel;
using Wolverine.Tracking;

namespace BackofficeUsers.Tests;

public sealed class BackofficeUsersTests(TestHost host)
{
    [Fact]
    public async Task Signing_in_to_the_backoffice_creates_a_user_with_no_role()
    {
        var userId = Guid.CreateVersion7();

        await host.Host.SendMessageAndWaitAsync(new UserSignedIn(userId, "Backoffice", "new@example.com", "New Person"));
        await host.Host.SendMessageAndWaitAsync(new UserSignedIn(userId, "Backoffice", "new@example.com", "New Name"));

        var user = await host.InScope(services => services.GetRequiredService<BackofficeUsersDbContext>().Users
            .Include(candidate => candidate.Roles)
            .SingleAsync(candidate => candidate.Id == userId, TestContext.Current.CancellationToken));
        Assert.Equal("New Name", user.DisplayName);
        Assert.Empty(user.Roles);
    }

    [Fact]
    public async Task Signing_in_to_another_app_creates_no_backoffice_user()
    {
        var userId = Guid.CreateVersion7();

        await host.Host.SendMessageAndWaitAsync(new UserSignedIn(userId, "Storefront", null, null));

        var exists = await host.InScope(services => services.GetRequiredService<BackofficeUsersDbContext>().Users
            .AnyAsync(candidate => candidate.Id == userId, TestContext.Current.CancellationToken));
        Assert.False(exists);
    }

    [Fact]
    public async Task A_role_holds_only_permissions_that_exist_in_code()
    {
        var failure = await Assert.ThrowsAsync<ValidationException>(() =>
            host.Host.InvokeMessageAndWaitAsync<Result<Guid>>(new CreateBackofficeRole("Hacker", ["orders:delete-all"])));

        Assert.Equal("Permissions", Assert.Single(failure.Errors).PropertyName);
    }

    [Fact]
    public async Task A_role_name_is_used_once()
    {
        await host.Host.InvokeMessageAndWaitAsync<Result<Guid>>(new CreateBackofficeRole("Clerk", []));

        var (_, second) = await host.Host.InvokeMessageAndWaitAsync<Result<Guid>>(new CreateBackofficeRole("Clerk", []));

        Assert.Equal("backoffice_users.role_name_taken", second!.Error!.Code);
    }

    [Fact]
    public async Task A_user_gets_the_permissions_of_their_roles()
    {
        var userId = Guid.CreateVersion7();
        await host.Host.SendMessageAndWaitAsync(new UserSignedIn(userId, "Backoffice", "w@example.com", "Warehouse"));
        var (_, role) = await host.Host.InvokeMessageAndWaitAsync<Result<Guid>>(
            new CreateBackofficeRole("Warehouse", [BackofficePermissions.OrdersRead]));

        var (_, assigned) = await host.Host.InvokeMessageAndWaitAsync<Result>(
            new AssignBackofficeRoles(userId, [role!.Value]));
        var (_, changed) = await host.Host.InvokeMessageAndWaitAsync<Result>(new SetBackofficeRolePermissions(
            role.Value, [BackofficePermissions.OrdersRead, BackofficePermissions.OrdersShip]));

        Assert.True(assigned!.IsSuccess);
        Assert.True(changed!.IsSuccess);

        var permissions = await host.InScope(async services =>
        {
            var roles = await services.GetRequiredService<BackofficeUsersDbContext>().Users
                .Where(user => user.Id == userId)
                .SelectMany(user => user.Roles)
                .Select(assignment => assignment.Role.Permissions)
                .ToListAsync(TestContext.Current.CancellationToken);
            return roles.SelectMany(list => list).ToList();
        });
        Assert.Equal([BackofficePermissions.OrdersRead, BackofficePermissions.OrdersShip], permissions);
    }

    [Fact]
    public async Task Assigning_a_role_that_does_not_exist_is_refused()
    {
        var userId = Guid.CreateVersion7();
        await host.Host.SendMessageAndWaitAsync(new UserSignedIn(userId, "Backoffice", null, "Someone"));

        var (_, result) = await host.Host.InvokeMessageAndWaitAsync<Result>(
            new AssignBackofficeRoles(userId, [Guid.CreateVersion7()]));

        Assert.Equal("backoffice_users.role_not_found", result!.Error!.Code);
    }
}
