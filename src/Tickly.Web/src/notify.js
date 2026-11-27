import { toast } from 'react-toastify';
import { errorMessage } from './api/client';

// Thin wrapper so every toast in the app goes through one place.
export const notify = {
  success: (msg, opts) => toast.success(msg, opts),
  info: (msg, opts) => toast.info(msg, opts),
  warning: (msg, opts) => toast.warning(msg, opts),
  error: (err, fallback, opts) =>
    toast.error(typeof err === 'string' ? err : errorMessage(err, fallback), opts),
};
