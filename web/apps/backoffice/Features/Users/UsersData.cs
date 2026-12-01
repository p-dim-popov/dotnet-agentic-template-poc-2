using System.Reactive;
using Backoffice.Web.Client;
using Backoffice.Web.Client.Models;
using Backoffice.Web.Features.Auth;
using Fetchling.Core;

namespace Backoffice.Web.Features.Users;

/// <summary>
/// The queries and mutations of the user management screen. Every API call of this feature is in this file.
/// </summary>
internal sealed class UsersData : IDisposable
{
    private static readonly QueryKey UsersKey = QueryKey.From("users");
    private static readonly QueryKey RolesKey = QueryKey.From("roles");

    private readonly BackofficeApi _api;
    private readonly IQueryClient _queries;

    public UsersData(BackofficeApi api, IQueryClient queries)
    {
        _api = api;
        _queries = queries;

        Users = queries.CreateQuery(new QueryOptions<Unit, List<UserListResponse>>
        {
            Name = "users",
            KeyFactory = _ => UsersKey,
            Fetcher = async (_, cancellationToken) =>
                await api.Api.V1.Users.GetAsync(cancellationToken: cancellationToken) ?? [],
        });

        Roles = queries.CreateQuery(new QueryOptions<Unit, RoleListResponse>
        {
            Name = "roles",
            KeyFactory = _ => RolesKey,
            Fetcher = async (_, cancellationToken) =>
                await api.Api.V1.Roles.GetAsync(cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException("The backend sent no roles."),
        });
    }

    /// <summary>Operation UserList.</summary>
    public IQuery<Unit, List<UserListResponse>> Users { get; }

    /// <summary>Operation RoleList: the roles, and every permission a role can hold.</summary>
    public IQuery<Unit, RoleListResponse> Roles { get; }

    // Each method below makes a new mutation. The component that asks for it owns it and disposes it.
    // A change to roles can change what the signed-in user may do, so those mutations also refresh the user.

    /// <summary>Operation AssignRoles.</summary>
    public IMutation<RoleAssignment, Unit> AssignRoles() =>
        _queries.CreateMutation(new MutationOptions<RoleAssignment, Unit>
        {
            Name = "assignRoles",
            Mutator = async (assignment, cancellationToken) =>
            {
                await _api.Api.V1.Users[assignment.UserId].Roles.PutAsync(assignment.Body, cancellationToken: cancellationToken);
                return Unit.Default;
            },
            InvalidateKeys = [UsersKey, AuthData.UserKey],
        });

    /// <summary>Operation SetRolePermissions.</summary>
    public IMutation<RolePermissions, Unit> SetRolePermissions() =>
        _queries.CreateMutation(new MutationOptions<RolePermissions, Unit>
        {
            Name = "setRolePermissions",
            Mutator = async (change, cancellationToken) =>
            {
                await _api.Api.V1.Roles[change.RoleId].Permissions.PutAsync(change.Body, cancellationToken: cancellationToken);
                return Unit.Default;
            },
            InvalidateKeys = [RolesKey, AuthData.UserKey],
        });

    /// <summary>Operation CreateRole.</summary>
    public IMutation<CreateRoleRequest, CreateRoleResponse> CreateRole() =>
        _queries.CreateMutation(new MutationOptions<CreateRoleRequest, CreateRoleResponse>
        {
            Name = "createRole",
            Mutator = async (body, cancellationToken) =>
                await _api.Api.V1.Roles.PostAsync(body, cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException("The backend sent no role id."),
            InvalidateKeys = [RolesKey],
        });

    public void Dispose()
    {
        Users.Dispose();
        Roles.Dispose();
    }
}

internal sealed record RoleAssignment(Guid UserId, AssignRolesRequest Body);

internal sealed record RolePermissions(Guid RoleId, SetRolePermissionsRequest Body);
