using Platform.Kernel;

namespace BackofficeUsers.Domain;

internal static class BackofficeUserErrors
{
    public static readonly Error UserNotFound =
        Error.NotFound("backoffice_users.user_not_found", "The user does not exist.");

    public static readonly Error RoleNotFound =
        Error.NotFound("backoffice_users.role_not_found", "The role does not exist.");

    public static readonly Error RoleNameTaken =
        Error.Conflict("backoffice_users.role_name_taken", "Another role already has this name.");
}
