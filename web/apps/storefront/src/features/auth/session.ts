import { type QueryClient, queryOptions, useSuspenseQuery } from '@tanstack/react-query';

import { userQueryKey } from '../../client/@tanstack/react-query.gen';
import { user } from '../../client/sdk.gen';
import type { UserResponse } from '../../client/types.gen';

/** The signed-in user, or `null` when nobody is signed in. Any failure other than 401 is an error. */
const sessionQuery = queryOptions({
  queryKey: userQueryKey(),
  queryFn: async ({ signal }): Promise<UserResponse | null> => {
    const { data, error, response } = await user({ signal });

    if (response?.status === 401) {
      return null;
    }
    if (data === undefined) {
      throw error;
    }
    return data;
  },
  staleTime: 30_000,
});

/** For loaders: resolves once the app knows who is signed in. */
export function ensureSession(queryClient: QueryClient): Promise<UserResponse | null> {
  return queryClient.ensureQueryData(sessionQuery);
}

/** Fetches the user again, for example after the display name changed. */
export function refreshSession(queryClient: QueryClient): Promise<void> {
  return queryClient.invalidateQueries({ queryKey: sessionQuery.queryKey });
}

/** Records that the backend no longer knows the session, so the app shows the sign-in page. */
export function markSignedOut(queryClient: QueryClient): void {
  queryClient.setQueryData(sessionQuery.queryKey, null);
}

/** The signed-in user, or `null`. The root loader has fetched it before anything renders. */
export function useSession(): UserResponse | null {
  return useSuspenseQuery(sessionQuery).data;
}
