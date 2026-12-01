import { type ErrorComponentProps, Link, useRouter } from '@tanstack/react-router';

import { problemMessages } from '../../lib/problem';

/** Shown while a route's loader runs for longer than a moment. */
export function PendingPage() {
  return <p className="notice">Loading…</p>;
}

/** Shown when a loader or a page fails. */
export function ErrorPage({ error }: ErrorComponentProps) {
  const router = useRouter();

  return (
    <section className="panel" role="alert">
      <h1>Something went wrong</h1>
      {problemMessages(error).map((message) => (
        <p key={message}>{message}</p>
      ))}
      <button type="button" onClick={() => void router.invalidate()}>
        Try again
      </button>
    </section>
  );
}

export function NotFoundPage() {
  return (
    <section className="panel">
      <h1>Page not found</h1>
      <p>
        <Link to="/">Back to the shop</Link>
      </p>
    </section>
  );
}
