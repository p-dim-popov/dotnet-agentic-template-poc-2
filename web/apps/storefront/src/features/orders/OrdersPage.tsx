import { useMutation, useQueryClient, useSuspenseQuery } from '@tanstack/react-query';
import { createColumnHelper, tableFeatures, useTable } from '@tanstack/react-table';

import {
  cancelMyOrderMutation,
  myOrdersOptions,
  myOrdersQueryKey,
  productListQueryKey,
} from '../../client/@tanstack/react-query.gen';
import type { MyOrdersResponse } from '../../client/types.gen';
import { formatDateTime, formatMoney } from '../../lib/format';
import { problemMessages } from '../../lib/problem';
import { useCan } from '../auth';

// An order is confirmed a moment after it is placed, so the list is fetched again until none is waiting.
const waitingStatus = 'Placed';
const refetchWhileWaitingMs = 2000;

const features = tableFeatures({});
const column = createColumnHelper<typeof features, MyOrdersResponse>();

const columns = column.columns([
  column.accessor('placedAt', { header: 'Placed', cell: ({ row }) => formatDateTime(row.original.placedAt) }),
  column.accessor('status', { header: 'Status' }),
  column.accessor('total', {
    header: 'Total',
    cell: ({ row }) => formatMoney(row.original.total, row.original.currency),
  }),
  column.display({
    id: 'lines',
    header: 'Products',
    cell: ({ row }) => row.original.lines.map((line) => `${line.quantity} × ${line.product}`).join(', '),
  }),
  column.display({
    id: 'actions',
    header: () => <span className="visually-hidden">Actions</span>,
    cell: ({ row }) => <CancelOrder order={row.original} />,
  }),
]);

function CancelOrder({ order }: { order: MyOrdersResponse }) {
  const can = useCan();
  const queryClient = useQueryClient();

  const cancel = useMutation({
    ...cancelMyOrderMutation(),
    // A cancelled order changes this list and gives its stock back.
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: myOrdersQueryKey() }),
        queryClient.invalidateQueries({ queryKey: productListQueryKey() }),
      ]),
  });

  if (!order.canCancel || !can('orders:cancel-own')) {
    return null;
  }

  return (
    <>
      <button
        type="button"
        disabled={cancel.isPending}
        data-testid="cancel-order"
        onClick={() => cancel.mutate({ path: { orderId: order.id } })}
      >
        {cancel.isPending ? 'Cancelling…' : 'Cancel'}
      </button>
      {cancel.isError && (
        <p className="field-error" role="alert" data-testid="cancel-error">
          {problemMessages(cancel.error).join(' ')}
        </p>
      )}
    </>
  );
}

/** The customer's own orders, newest state included. */
export function OrdersPage() {
  const can = useCan();

  if (!can('orders:read-own')) {
    return <p className="notice">You do not have permission to see orders.</p>;
  }

  return <OrderTable />;
}

function OrderTable() {
  const { data: orders } = useSuspenseQuery({
    ...myOrdersOptions(),
    refetchInterval: (query) =>
      query.state.data?.some((order) => order.status === waitingStatus) ? refetchWhileWaitingMs : false,
  });
  const table = useTable({ features, columns, data: orders, getRowId: (order) => order.id });

  return (
    <>
      <h1>My orders</h1>

      {orders.length === 0 ? (
        <p className="notice">You have not placed an order yet.</p>
      ) : (
        <table>
          <thead>
            {table.getHeaderGroups().map((group) => (
              <tr key={group.id}>
                {group.headers.map((header) => (
                  <th key={header.id} scope="col">
                    <table.FlexRender header={header} />
                  </th>
                ))}
              </tr>
            ))}
          </thead>
          <tbody>
            {table.getRowModel().rows.map((row) => (
              <tr key={row.id} data-testid="order-row" data-status={row.original.status}>
                {row.getAllCells().map((cell) => (
                  <td key={cell.id}>
                    <table.FlexRender cell={cell} />
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  );
}
