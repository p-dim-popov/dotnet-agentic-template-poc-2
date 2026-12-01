using System.Reactive;
using Backoffice.Web.Client;
using Fetchling.Core;

namespace Backoffice.Web.Features.Auth;

/// <summary>The query that asks the backend who the user is.</summary>
internal sealed class AuthData : IDisposable
{
    /// <summary>Invalidate this key after a change that can alter the user's own permissions.</summary>
    public static readonly QueryKey UserKey = QueryKey.From("user");

    public AuthData(BackofficeApi api, IQueryClient queries)
    {
        User = queries.CreateQuery(new QueryOptions<Unit, SignedInUser>
        {
            Name = "user",
            KeyFactory = _ => UserKey,
            Fetcher = async (_, cancellationToken) =>
            {
                var user = await api.Bff.User.GetAsync(cancellationToken: cancellationToken)
                    ?? throw new InvalidOperationException("The backend sent no user.");

                return SignedInUser.From(user);
            },
        });
    }

    /// <summary>Fails with status 401 when nobody is signed in.</summary>
    public IQuery<Unit, SignedInUser> User { get; }

    public void Dispose() => User.Dispose();
}
