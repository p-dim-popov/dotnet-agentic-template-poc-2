import type { UserResponse } from '../../client/types.gen';
import { useSession } from './session';

/**
 * The permission strings of this app, as `/bff/user` returns them.
 * The backend defines and enforces them. The frontend only hides controls.
 */
export type Permission =
  | 'catalog:browse'
  | 'orders:place'
  | 'orders:read-own'
  | 'orders:cancel-own'
  | 'profile:edit';

export function can(user: Pick<UserResponse, 'permissions'> | null, permission: Permission): boolean {
  return user?.permissions.includes(permission) ?? false;
}

/** `const can = useCan(); can('orders:place')` */
export function useCan(): (permission: Permission) => boolean {
  const user = useSession();
  return (permission) => can(user, permission);
}
