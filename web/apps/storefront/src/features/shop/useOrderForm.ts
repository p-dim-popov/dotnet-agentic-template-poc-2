import { useForm } from '@tanstack/react-form';
import { useMutation, useQueryClient } from '@tanstack/react-query';

import {
  myOrdersQueryKey,
  placeOrderMutation,
  productListQueryKey,
} from '../../client/@tanstack/react-query.gen';
import { emptyOrder, orderError, toLines } from './order-rules';

/** The order form: one quantity per product, sent as one order. */
export function useOrderForm() {
  const queryClient = useQueryClient();

  const placeOrder = useMutation({
    ...placeOrderMutation(),
    // The order changes the stock and the customer's order list.
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: productListQueryKey() }),
        queryClient.invalidateQueries({ queryKey: myOrdersQueryKey() }),
      ]),
  });

  const form = useForm({
    defaultValues: emptyOrder,
    validators: { onChange: ({ value }) => orderError(value) },
    onSubmit: async ({ value, formApi }) => {
      try {
        await placeOrder.mutateAsync({ body: { lines: toLines(value) } });
        formApi.reset();
      } catch {
        // The page shows `placeOrder.error`.
      }
    },
  });

  return { form, placeOrder };
}

export type OrderForm = ReturnType<typeof useOrderForm>['form'];
