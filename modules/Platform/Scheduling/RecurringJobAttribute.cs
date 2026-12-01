using Platform.Kernel;

[assembly: ModuleTier(Tier.Platform)]

namespace Platform.Scheduling;

/// <summary>
/// Marks a message as a job that is published on a cron schedule. A normal handler runs it.
/// Platform.Messaging reads the attribute and gives the schedule to Wolverine, which keeps it on one node,
/// so the job runs once however many instances there are.
/// </summary>
/// <param name="cron">Five fields, or six with seconds first.</param>
[AttributeUsage(AttributeTargets.Class)]
public sealed class RecurringJobAttribute(string cron) : Attribute
{
    public string Cron { get; } = cron;
}
