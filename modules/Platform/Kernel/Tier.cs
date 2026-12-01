namespace Platform.Kernel;

/// <summary>The four tiers. A module may depend on its own tier or a lower one.</summary>
public enum Tier
{
    Platform = 0,
    Integration = 1,
    Domain = 2,
    Experience = 3,
}

/// <summary>Marks every project of a module with its tier. The architecture tests read this, not the folder.</summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class ModuleTierAttribute(Tier tier) : Attribute
{
    public Tier Tier { get; } = tier;
}
