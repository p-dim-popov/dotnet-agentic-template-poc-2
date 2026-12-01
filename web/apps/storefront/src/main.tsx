import './styles.css';

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createRouter, RouterProvider } from '@tanstack/react-router';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';

import { markSignedOut } from './features/auth';
import { ErrorPage, NotFoundPage, PendingPage } from './features/shell';
import { configureApiClient } from './lib/api-client';
import { routeTree } from './routeTree.gen';

// A failed request is shown at once. The user decides whether to try again.
const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });

// A 401 on any request means the session has ended, so the app goes back to the sign-in page.
configureApiClient({ onUnauthorized: () => markSignedOut(queryClient) });

const router = createRouter({
  routeTree,
  context: { queryClient },
  // TanStack Query owns the cache, so the router keeps none of its own.
  defaultPreloadStaleTime: 0,
  defaultPendingComponent: PendingPage,
  defaultErrorComponent: ErrorPage,
  defaultNotFoundComponent: NotFoundPage,
});

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>
  </StrictMode>,
);
