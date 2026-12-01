import type { QueryClient } from '@tanstack/react-query';

import { myOrdersOptions } from '../../client/@tanstack/react-query.gen';
import { can, ensureSession } from '../auth';

/** Fetches what the orders page shows, when the user may see it. */
export async function loadOrdersPage(queryClient: QueryClient): Promise<void> {
  if (can(await ensureSession(queryClient), 'orders:read-own')) {
    await queryClient.ensureQueryData(myOrdersOptions());
  }
}
