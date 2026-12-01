import { useSuspenseQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { createColumnHelper, tableFeatures, useTable } from '@tanstack/react-table';
import { useMemo } from 'react';

import { productListOptions } from '../../client/@tanstack/react-query.gen';
import type { ProductListResponse } from '../../client/types.gen';
import { validationMessages } from '../../lib/form';
import { FormErrors } from '../../lib/FormErrors';
import { formatMoney } from '../../lib/format';
import { problemMessages } from '../../lib/problem';
import { useCan } from '../auth';
import { quantityError } from './order-rules';
import { type OrderForm, useOrderForm } from './useOrderForm';

const features = tableFeatures({});
const column = createColumnHelper<typeof features, ProductListResponse>();

function productColumns(form: OrderForm, canOrder: boolean) {
  return column.columns([
    column.accessor('name', { header: 'Product' }),
    column.accessor('price', {
      header: 'Price',
      cell: ({ row }) => formatMoney(row.original.price, row.original.currency),
    }),
    column.accessor('inStock', { header: 'In stock' }),
    ...(canOrder
      ? [
          column.display({
            id: 'quantity',
            header: 'Quantity',
            cell: ({ row }) => <QuantityInput form={form} product={row.original} />,
          }),
        ]
      : []),
  ]);
}

function QuantityInput({ form, product }: { form: OrderForm; product: ProductListResponse }) {
  return (
    <form.Field
      name={`quantities.${product.id}`}
      validators={{ onChange: ({ value }) => quantityError(value, product.name) }}
    >
      {(field) => (
        <input
          type="number"
          inputMode="numeric"
          min={0}
          max={100}
          step={1}
          placeholder="0"
          aria-label={`Quantity of ${product.name}`}
          aria-invalid={field.state.meta.errors.length > 0}
          data-testid="quantity-input"
          value={field.state.value || ''}
          onChange={(event) => field.handleChange(Number(event.target.value))}
          onBlur={field.handleBlur}
        />
      )}
    </form.Field>
  );
}

/** The shop: what the customer can order, and the order form when they may place one. */
export function ShopPage() {
  const can = useCan();

  if (!can('catalog:browse')) {
    return <p className="notice">You do not have permission to browse the products.</p>;
  }

  return <ProductOrderForm canOrder={can('orders:place')} />;
}

function ProductOrderForm({ canOrder }: { canOrder: boolean }) {
  const { data: products } = useSuspenseQuery(productListOptions());
  const { form, placeOrder } = useOrderForm();
  const columns = useMemo(() => productColumns(form, canOrder), [form, canOrder]);
  const table = useTable({ features, columns, data: products, getRowId: (product) => product.id });

  return (
    <form
      noValidate
      onSubmit={(event) => {
        event.preventDefault();
        // A new attempt clears the outcome of the last one.
        placeOrder.reset();
        void form.handleSubmit();
      }}
    >
      <h1>Shop</h1>

      {products.length === 0 ? (
        <p className="notice">There are no products to order right now.</p>
      ) : (
        <table>
          <thead>
            {table.getHeaderGroups().map((group) => (
              <tr key={group.id}>
                {group.headers.map((header) => (
                  <th key={header.id} scope="col">
                    <table.FlexRender header={header} />
                  </th>
                ))}
              </tr>
            ))}
          </thead>
          <tbody>
            {table.getRowModel().rows.map((row) => (
              <tr key={row.id} data-testid="product-row" data-product-name={row.original.name}>
                {row.getAllCells().map((cell) => (
                  <td key={cell.id}>
                    <table.FlexRender cell={cell} />
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {canOrder && products.length > 0 && (
        <>
          <form.Subscribe selector={validationMessages}>
            {(messages) => (
              <FormErrors
                messages={
                  messages.length > 0 || !placeOrder.isError ? messages : problemMessages(placeOrder.error)
                }
              />
            )}
          </form.Subscribe>

          <form.Subscribe selector={(state) => state.isSubmitting}>
            {(isSubmitting) => (
              <button type="submit" className="primary" disabled={isSubmitting} data-testid="place-order">
                {isSubmitting ? 'Placing order…' : 'Place order'}
              </button>
            )}
          </form.Subscribe>
        </>
      )}

      {placeOrder.isSuccess && (
        <p className="success" role="status" data-testid="order-placed">
          Your order is placed. <Link to="/orders">See my orders</Link>
        </p>
      )}
    </form>
  );
}
