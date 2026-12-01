using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Platform.Kernel;

namespace Integration.Identity.Domain;

/// <summary>The root account: our user id, linked to the identity provider and its subject id.</summary>
[Index(nameof(Provider), nameof(Subject), IsUnique = true)]
public sealed class Account : Entity
{
    private Account()
    {
    }

    internal Account(string provider, string subject, DateTimeOffset now, Guid? id = null)
    {
        Id = id ?? Id;
        Provider = provider;
        Subject = subject;
        CreatedAt = now;
    }

    [MaxLength(100)]
    public string Provider { get; private set; } = null!;

    [MaxLength(200)]
    public string Subject { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }
}
