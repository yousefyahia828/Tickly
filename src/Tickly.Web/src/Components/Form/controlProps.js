// aria wiring for a control inside <FormField id=...>: marks it invalid and links it to its error text.
export const controlProps = (id, error) => ({
  id,
  'aria-invalid': error ? true : undefined,
  'aria-describedby': error ? `${id}-error` : undefined,
});
