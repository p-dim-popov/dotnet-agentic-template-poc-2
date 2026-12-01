import type { QueryClient } from '@tanstack/react-query';
import { createRootRouteWithContext } from '@tanstack/react-router';

import { ensureSession } from '../features/auth';
import { AppShell } from '../features/shell';

export const Route = createRootRouteWithContext<{ queryClient: QueryClient }>()({
  loader: ({ context }) => ensureSession(context.queryClient),
  component: AppShell,
});
