import { createFileRoute } from '@tanstack/react-router';

import { loadShopPage, ShopPage } from '../features/shop';

export const Route = createFileRoute('/')({
  loader: ({ context }) => loadShopPage(context.queryClient),
  component: ShopPage,
});
