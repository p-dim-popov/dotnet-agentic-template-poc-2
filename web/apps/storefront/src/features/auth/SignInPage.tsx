import { loginUrl } from './urls';

/** Shown when nobody is signed in. Sign-in starts only on a click, so the app can never loop. */
export function SignInPage() {
  const signIn = () => {
    const { pathname, search, hash } = window.location;
    window.location.assign(loginUrl(pathname + search + hash));
  };

  return (
    <section className="panel">
      <h1>Sign in</h1>
      <p>Sign in to browse products and place orders.</p>
      <button type="button" className="primary" data-testid="sign-in" onClick={signIn}>
        Sign in
      </button>
    </section>
  );
}
