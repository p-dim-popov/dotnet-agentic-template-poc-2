import { client } from '../../client/client.gen';
import type { LoginData, LogoutData } from '../../client/types.gen';

// Sign-in and sign-out are browser navigations, not API calls, so the generated `login` and `logout`
// functions cannot be used. These are the only URLs in app code. Their types come from the generated
// client, so a path the backend changes fails the typecheck here.
const loginPath: LoginData['url'] = '/bff/login';
export const logoutPath: LogoutData['url'] = '/bff/logout';

/** Where to send the browser to sign in. `returnUrl` must be a local path. */
export function loginUrl(returnUrl: string): string {
  return client.buildUrl<LoginData>({ url: loginPath, query: { returnUrl } });
}
