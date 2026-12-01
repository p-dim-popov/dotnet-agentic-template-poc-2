/** The part of a TanStack Form state that holds validation errors. */
interface FormErrorState {
  errors: readonly unknown[];
  fieldMeta: Partial<Record<string, { errors?: readonly unknown[] }>>;
}

/** Every validation message of a form, form-level first. A selector for `form.Subscribe`. */
export function validationMessages(state: FormErrorState): string[] {
  const fieldErrors = Object.values(state.fieldMeta).flatMap((meta) => meta?.errors ?? []);
  return [...state.errors, ...fieldErrors].filter((error) => typeof error === 'string');
}
