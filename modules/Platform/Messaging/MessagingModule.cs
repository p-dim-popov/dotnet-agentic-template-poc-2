using System.Reflection;
using JasperFx;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Platform.Kernel;
using Platform.Persistence;
using Platform.Scheduling;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.FluentValidation;
using Wolverine.Postgresql;

[assembly: ModuleTier(Tier.Platform)]

namespace Platform.Messaging;

/// <summary>
/// Wolverine runs the handlers, carries events between modules, keeps the outbox and schedules jobs.
/// </summary>
internal sealed class MessagingModule : IModule
{
    public const string Schema = "wolverine";

    public void Register(IHostApplicationBuilder builder)
    {
        var catalog = builder.Modules();
        var connectionString = builder.Configuration.GetConnectionString(PersistenceExtensions.DefaultConnectionName);

        if (connectionString is not null)
        {
            builder.Services.AddScoped<IStoreMigration, MessageStoreMigration>();
        }

        builder.UseWolverine(options =>
        {
            foreach (var assembly in catalog.Assemblies)
            {
                options.Discovery.IncludeAssembly(assembly);
            }

            // Two modules can handle one event. Each handler gets its own queue, transaction and retries.
            options.MultipleHandlerBehavior = MultipleHandlerBehavior.Separated;

            options.UseEntityFrameworkCoreTransactions();
            options.Policies.AutoApplyTransactions();

            // The outbox: an event is stored in the same transaction as the data it describes.
            // Tools that build the host without a database (dotnet-ef, the OpenAPI writer) skip it.
            if (connectionString is not null)
            {
                options.PersistMessagesWithPostgresql(connectionString, Schema);
                options.Policies.UseDurableLocalQueues();
            }

            // The migration worker creates Wolverine's tables. No instance changes the schema.
            options.AutoBuildMessageStorageOnStartup = AutoCreate.None;

            // Business rules of a command run in its FluentValidation validator, before the handler.
            options.UseFluentValidation();

            // Events are retried, then dead-lettered. A command sent by an endpoint fails at once.
            options.Policies.Add<RetryEventsPolicy>();

            // Jobs: every message type that carries [RecurringJob] is published on its schedule.
            foreach (var job in catalog.Assemblies.SelectMany(assembly => assembly.GetTypes()))
            {
                if (job.GetCustomAttribute<RecurringJobAttribute>() is { } schedule)
                {
                    options.Schedules.ScheduleRecurring(job.Name, schedule.Cron, _ => Activator.CreateInstance(job)!);
                }
            }
        });
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
    }
}
