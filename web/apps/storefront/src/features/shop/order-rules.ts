import type { PlaceOrderRequestLine } from '../../client/types.gen';

// These rules mirror the backend's shape rules for `PlaceOrderRequest`, so the customer hears about
// a mistake before the request is sent. The backend owns the rules and checks them again.
const maxQuantity = 100;
const maxLines = 20;

/** The quantity the customer typed for each product id. A missing entry or 0 means "not ordered". */
export interface OrderFormValues {
  quantities: Record<string, number>;
}

export const emptyOrder: OrderFormValues = { quantities: {} };

export function quantityError(quantity: number | undefined, productName: string): string | undefined {
  const value = quantity ?? 0;
  return Number.isInteger(value) && value >= 0 && value <= maxQuantity
    ? undefined
    : `${productName}: the quantity must be a whole number from 1 to ${maxQuantity}.`;
}

export function orderError(order: OrderFormValues): string | undefined {
  const lines = toLines(order);
  if (lines.length === 0) {
    return 'Enter a quantity for at least one product.';
  }
  if (lines.length > maxLines) {
    return `One order holds at most ${maxLines} different products.`;
  }
  return undefined;
}

export function toLines(order: OrderFormValues): PlaceOrderRequestLine[] {
  return Object.entries(order.quantities)
    .filter(([, quantity]) => quantity > 0)
    .map(([productId, quantity]) => ({ productId, quantity }));
}
