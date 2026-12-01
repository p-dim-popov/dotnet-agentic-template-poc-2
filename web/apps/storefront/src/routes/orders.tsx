import { createFileRoute } from '@tanstack/react-router';

import { loadOrdersPage, OrdersPage } from '../features/orders';

export const Route = createFileRoute('/orders')({
  loader: ({ context }) => loadOrdersPage(context.queryClient),
  component: OrdersPage,
});
