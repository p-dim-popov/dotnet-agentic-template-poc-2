import type { QueryClient } from '@tanstack/react-query';

import { productListOptions } from '../../client/@tanstack/react-query.gen';
import { can, ensureSession } from '../auth';

/** Fetches what the shop page shows, when the user may see it. */
export async function loadShopPage(queryClient: QueryClient): Promise<void> {
  if (can(await ensureSession(queryClient), 'catalog:browse')) {
    await queryClient.ensureQueryData(productListOptions());
  }
}
