using Integration.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Platform.Persistence;

namespace Integration.Identity.Persistence;

/// <summary>
/// The root accounts of the test users. The subject ids are the user ids that the committed Keycloak realm file pins.
/// </summary>
internal sealed class IdentityDemoData(IdentityDbContext db, TimeProvider time) : IDemoData
{
    public const string Provider = "oidc";

    // Our user ids of the test users. The users modules repeat these ids in their own demo data.
    public static readonly Guid Ada = new("a0000000-0000-7000-8000-000000000001");
    public static readonly Guid Sam = new("a0000000-0000-7000-8000-000000000002");
    public static readonly Guid Carol = new("a0000000-0000-7000-8000-000000000003");

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.Accounts.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = time.GetUtcNow();
        db.Accounts.AddRange(
            new Account(Provider, "11111111-1111-4111-8111-111111111111", now, Ada),
            new Account(Provider, "22222222-2222-4222-8222-222222222222", now, Sam),
            new Account(Provider, "33333333-3333-4333-8333-333333333333", now, Carol));

        await db.SaveChangesAsync(cancellationToken);
    }
}
