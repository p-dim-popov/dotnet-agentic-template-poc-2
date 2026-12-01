using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Platform.Kernel;

namespace StorefrontUsers.Domain;

/// <summary>A role is data: a name and a list of permissions. Admins create and edit roles.</summary>
[Index(nameof(Name), IsUnique = true)]
public sealed class StorefrontRole : Entity
{
    private StorefrontRole()
    {
    }

    internal StorefrontRole(string name, IEnumerable<string> permissions, Guid? id = null)
    {
        Id = id ?? Id;
        Name = name;
        Permissions = [.. permissions.Distinct().Order(StringComparer.Ordinal)];
    }

    [MaxLength(100)]
    public string Name { get; internal set; } = null!;

    public List<string> Permissions { get; internal set; } = [];
}
