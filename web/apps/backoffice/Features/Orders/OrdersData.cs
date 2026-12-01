using System.Reactive;
using Backoffice.Web.Client;
using Backoffice.Web.Client.Models;
using Fetchling.Core;

namespace Backoffice.Web.Features.Orders;

/// <summary>
/// The queries and mutations of the order screens. Every API call of this feature is in this file.
/// </summary>
internal sealed class OrdersData : IDisposable
{
    private const string OrdersScope = "orders";

    private readonly BackofficeApi _api;
    private readonly IQueryClient _queries;

    public OrdersData(BackofficeApi api, IQueryClient queries)
    {
        _api = api;
        _queries = queries;

        Orders = queries.CreateQuery(new QueryOptions<Unit, List<OrderListResponse>>
        {
            Name = "orders",
            KeyFactory = _ => QueryKey.From(OrdersScope),
            Fetcher = async (_, cancellationToken) =>
                await api.Api.V1.Orders.GetAsync(cancellationToken: cancellationToken) ?? [],
        });

        OrderDetails = queries.CreateQuery(new QueryOptions<Guid, OrderDetailsResponse>
        {
            Name = "orderDetails",
            KeyFactory = orderId => QueryKey.From(OrdersScope, orderId),
            Fetcher = async (orderId, cancellationToken) =>
                await api.Api.V1.Orders[orderId].GetAsync(cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException("The backend sent no order."),
        });
    }

    /// <summary>Operation OrderList.</summary>
    public IQuery<Unit, List<OrderListResponse>> Orders { get; }

    /// <summary>Operation OrderDetails. Set the order id as its argument.</summary>
    public IQuery<Guid, OrderDetailsResponse> OrderDetails { get; }

    // Each method below makes a new mutation. The component that asks for it owns it and disposes it.

    /// <summary>Operation ShipOrder.</summary>
    public IMutation<Guid, Unit> ShipOrder() =>
        _queries.CreateMutation(new MutationOptions<Guid, Unit>
        {
            Name = "shipOrder",
            Mutator = async (orderId, cancellationToken) =>
            {
                await _api.Api.V1.Orders[orderId].Ship.PostAsync(cancellationToken: cancellationToken);
                return Unit.Default;
            },
            OnSuccess = (_, _) => InvalidateOrders(),
        });

    /// <summary>Operation CancelOrder.</summary>
    public IMutation<Guid, Unit> CancelOrder() =>
        _queries.CreateMutation(new MutationOptions<Guid, Unit>
        {
            Name = "cancelOrder",
            Mutator = async (orderId, cancellationToken) =>
            {
                await _api.Api.V1.Orders[orderId].Cancel.PostAsync(cancellationToken: cancellationToken);
                return Unit.Default;
            },
            OnSuccess = (_, _) => InvalidateOrders(),
        });

    // The list and every order's details start with the same key part, so one call refreshes both.
    private void InvalidateOrders() => _queries.Invalidate(key => key.Parts is [OrdersScope, ..]);

    public void Dispose()
    {
        Orders.Dispose();
        OrderDetails.Dispose();
    }
}
