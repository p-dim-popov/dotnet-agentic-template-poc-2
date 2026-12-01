using JasperFx;
using JasperFx.CodeGeneration;
using JasperFx.Core;
using Wolverine.Configuration;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace Platform.Messaging;

/// <summary>Retries a failed event handler after 100 ms, 500 ms and 2 s, then moves the event to the dead-letter queue.</summary>
internal sealed class RetryEventsPolicy : IHandlerPolicy
{
    public void Apply(IReadOnlyList<HandlerChain> chains, GenerationRules rules, IServiceContainer container)
    {
        foreach (var chain in chains.Where(chain => chain.MessageType.IsAssignableTo(typeof(IIntegrationEvent))))
        {
            chain.OnException<Exception>()
                .RetryWithCooldown(100.Milliseconds(), 500.Milliseconds(), 2.Seconds());
        }
    }
}
