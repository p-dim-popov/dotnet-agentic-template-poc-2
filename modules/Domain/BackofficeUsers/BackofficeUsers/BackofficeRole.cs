using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Platform.Kernel;

namespace BackofficeUsers;

/// <summary>A role is data: a name and a list of permissions. Admins create and edit roles.</summary>
[Index(nameof(Name), IsUnique = true)]
public sealed class BackofficeRole : Entity
{
    /// <summary>The role that exists in every environment and holds every permission of the app.</summary>
    public const string Admin = "Admin";

    private BackofficeRole()
    {
    }

    internal BackofficeRole(string name, IEnumerable<string> permissions, Guid? id = null)
    {
        Id = id ?? Id;
        Name = name;
        Permissions = [.. permissions.Distinct().Order(StringComparer.Ordinal)];
    }

    [MaxLength(100)]
    public string Name { get; internal set; } = null!;

    public List<string> Permissions { get; internal set; } = [];
}
