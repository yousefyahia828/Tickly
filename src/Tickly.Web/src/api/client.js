import axios from 'axios';

// Access token lives in memory only. The refresh token is expected to be an
// httpOnly cookie set by the API, which is why withCredentials is on.
let accessToken = null;
let onSessionExpired = () => {};

export const tokenStore = {
  get: () => accessToken,
  set: (token) => { accessToken = token; },
  clear: () => { accessToken = null; },
};
export const setSessionExpiredHandler = (fn) => { onSessionExpired = fn; };

const api = axios.create({ baseURL: '/api', withCredentials: true });

api.interceptors.request.use((config) => {
  if (accessToken) config.headers.Authorization = `Bearer ${accessToken}`;
  return config;
});

let refreshing = null;
export function refreshAccessToken() {
  if (!refreshing) {
    refreshing = axios
      .post('/api/auth/refresh', null, { withCredentials: true })
      .then((res) => { accessToken = res.data.accessToken; return accessToken; })
      .finally(() => { refreshing = null; });
  }
  return refreshing;
}

const NO_REFRESH = ['/auth/login', '/auth/register', '/auth/refresh', '/auth/forgot-password'];

api.interceptors.response.use(
  (res) => res,
  async (error) => {
    const { config, response } = error;
    // An expired/missing token is a bare 401; a business 401 (e.g. wrong current password) carries errors[].
    const businessError = Array.isArray(response?.data?.errors) && response.data.errors.length > 0;
    if (response?.status === 401 && !businessError && config && !config._retried && !NO_REFRESH.includes(config.url)) {
      config._retried = true;
      try {
        const token = await refreshAccessToken();
        config.headers.Authorization = `Bearer ${token}`;
        return api(config);
      } catch {
        accessToken = null;
        onSessionExpired();
      }
    }
    return Promise.reject(error);
  },
);

// Backend error contract (CustomResults.cs):
//   { status, title, errors: [{ code, field, description }] }
// `field` is filled ONLY for validation errors (camelCase property name, e.g. "email").
// For every other error type (Failure, NotFound, Conflict, Unauthorized, Forbidden) it is null,
// so those are routed to an input through `codeFields` ({ 'Users.EmailNotUnique': 'email' }),
// or shown as a form-level message when there is no mapping.
//
// Returns { status, message, fields, codes }:
//   fields  -> { [fieldName]: description } to show under the matching inputs
//   message -> one form-level message ('' when every error belongs to an input)
//   codes   -> all error codes, handy for branching (e.g. redirect on an invalid token)
// `knownFields` (optional) lists the inputs the form really has; a validation error for any other
// property falls back to the form-level message so nothing is silently dropped.
export function parseApiError(error, { codeFields = {}, knownFields, fallback = 'Something went wrong. Try again.' } = {}) {
  const res = error?.response;
  const out = { status: res?.status ?? 0, message: '', fields: {}, codes: [] };
  if (!res) { out.message = 'Cannot reach the server. Check your connection.'; return out; }
  if (res.status === 429) { out.message = 'Too many attempts. Wait a moment and try again.'; return out; }

  const data = res.data;
  const general = [];
  const place = (code, field, description) => {
    if (code) out.codes.push(code);
    const target = field ?? codeFields[code] ?? null;
    if (target && (!knownFields || knownFields.includes(target))) out.fields[target] ??= description;
    else general.push(description);
  };

  if (Array.isArray(data?.errors)) {
    data.errors.forEach((e) => e && place(e.code, e.field, e.description));
  } else if (data?.errors && typeof data.errors === 'object') {
    // ASP.NET default model-binding shape: { "Field": ["message"] } (no code, field is the key).
    Object.entries(data.errors).forEach(([key, msgs]) =>
      [].concat(msgs).forEach((m) => place(null, key ? key[0].toLowerCase() + key.slice(1) : null, String(m))));
  }

  if (general.length) out.message = general[0];
  else if (!Object.keys(out.fields).length) {
    if (data?.detail) out.message = data.detail;
    else if (res.status === 401) out.message = 'Your session has expired. Sign in again.';
    else if (res.status === 403) out.message = 'You are not allowed to do that.';
    else if (res.status === 404) out.message = 'Not found.';
    else out.message = fallback;
  }
  return out;
}

// One readable string, for places without per-field inputs (lists, toggles, row actions).
export function errorMessage(error, fallback) {
  const { message, fields } = parseApiError(error, { fallback });
  return message || Object.values(fields)[0] || fallback;
}

export default api;
