import { Link, Outlet } from '@tanstack/react-router';

import { SignInPage, SignOutButton, useCan, useSession } from '../auth';

/** The frame around every page: the header, and the sign-in page when nobody is signed in. */
export function AppShell() {
  const user = useSession();
  const can = useCan();

  return (
    <>
      <header className="app-header">
        <span className="app-name">Storefront</span>
        {user && (
          <>
            <nav>
              {can('catalog:browse') && (
                <Link to="/" activeOptions={{ exact: true }} data-testid="nav-shop">
                  Shop
                </Link>
              )}
              {can('orders:read-own') && (
                <Link to="/orders" data-testid="nav-orders">
                  My orders
                </Link>
              )}
              {can('profile:edit') && (
                <Link to="/profile" data-testid="nav-profile">
                  Profile
                </Link>
              )}
            </nav>
            <span className="user-name" data-testid="user-name">
              {user.name}
            </span>
            <SignOutButton />
          </>
        )}
      </header>
      <main>{user ? <Outlet /> : <SignInPage />}</main>
    </>
  );
}
