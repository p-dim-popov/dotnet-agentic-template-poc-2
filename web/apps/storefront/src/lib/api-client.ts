import { client } from '../client/client.gen';

// These three names are fixed by the backend's antiforgery setup.
const antiforgeryCookie = 'XSRF-TOKEN';
const antiforgeryHeader = 'X-XSRF-TOKEN';
export const antiforgeryFormField = '__RequestVerificationToken';

const readOnlyMethods = new Set(['GET', 'HEAD', 'OPTIONS', 'TRACE']);

/** The antiforgery token the backend handed out with `/bff/user`. Empty when there is none yet. */
export function antiforgeryToken(): string {
  const prefix = `${antiforgeryCookie}=`;
  const cookie = document.cookie.split('; ').find((entry) => entry.startsWith(prefix));
  return cookie ? decodeURIComponent(cookie.slice(prefix.length)) : '';
}

/**
 * Sets up the generated API client once, before the first request.
 * Requests go to the page's own origin with the session cookie.
 * Every mutating request carries the antiforgery header.
 */
export function configureApiClient(options: { onUnauthorized: () => void }): void {
  client.setConfig({
    credentials: 'same-origin',
    headers: { Accept: 'application/json, application/problem+json' },
  });

  client.interceptors.request.use((request) => {
    if (!readOnlyMethods.has(request.method)) {
      request.headers.set(antiforgeryHeader, antiforgeryToken());
    }
    return request;
  });

  client.interceptors.response.use((response) => {
    if (response.status === 401) {
      options.onUnauthorized();
    }
    return response;
  });

  // The backend answers 401 and 403 with no body. Keep the status, so a message can still be chosen.
  client.interceptors.error.use((error, response) => {
    if (error instanceof Error) {
      return error;
    }
    const body = typeof error === 'object' && error !== null ? (error as Record<string, unknown>) : {};
    return { ...body, status: body.status ?? response?.status };
  });
}
