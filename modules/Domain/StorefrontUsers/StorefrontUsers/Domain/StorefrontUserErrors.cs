using Platform.Kernel;

namespace StorefrontUsers.Domain;

internal static class StorefrontUserErrors
{
    public static readonly Error UserNotFound =
        Error.NotFound("storefront_users.user_not_found", "The user does not exist.");
}
