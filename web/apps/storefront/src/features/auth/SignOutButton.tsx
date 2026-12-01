import { useRef } from 'react';

import { antiforgeryFormField, antiforgeryToken } from '../../lib/api-client';
import { logoutPath } from './urls';

/**
 * Sign-out is a plain form POST: the backend answers with a redirect to the identity provider.
 * The token is read when the form is sent, because the cookie can change after the first render.
 */
export function SignOutButton() {
  const token = useRef<HTMLInputElement>(null);

  return (
    <form
      method="post"
      action={logoutPath}
      onSubmit={() => {
        if (token.current) {
          token.current.value = antiforgeryToken();
        }
      }}
    >
      <input ref={token} type="hidden" name={antiforgeryFormField} />
      <button type="submit" data-testid="sign-out">
        Sign out
      </button>
    </form>
  );
}
