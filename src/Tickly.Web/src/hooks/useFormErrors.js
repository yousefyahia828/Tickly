import { useCallback, useState } from 'react';
import { parseApiError } from '../api/client';

const NONE = { message: '', fields: {} };

// Holds the server's answer for one form: a form-level message plus per-field messages.
//   const { message, fields, apply, clear, clearField } = useFormErrors();
//   catch (err) { apply(err, { codeFields: { 'Users.EmailNotUnique': 'email' }, knownFields: ['email'] }); }
// `apply` returns the parsed error ({ status, codes, ... }) so callers can branch on it.
export default function useFormErrors() {
  const [state, setState] = useState(NONE);

  const apply = useCallback((error, options) => {
    const parsed = parseApiError(error, options);
    setState({ message: parsed.message, fields: parsed.fields });
    return parsed;
  }, []);

  const clear = useCallback(() => setState(NONE), []);

  // Typing in an input dismisses that input's server error.
  const clearField = useCallback((name) => {
    setState((s) => (s.fields[name] ? { ...s, fields: { ...s.fields, [name]: undefined } } : s));
  }, []);

  return { message: state.message, fields: state.fields, apply, clear, clearField };
}
