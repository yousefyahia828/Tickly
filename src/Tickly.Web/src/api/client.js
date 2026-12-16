import axios from 'axios';
import mockAdapter from './mock';
import { noteResponse } from '../serverClock';

// VITE_USE_MOCK=true runs the whole app against an in-browser fake API (no backend needed).
export const MOCK = import.meta.env.VITE_USE_MOCK === 'true';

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
const raw = axios.create({ baseURL: '/api', withCredentials: true }); // used for refresh: skips our interceptors
if (MOCK) { api.defaults.adapter = mockAdapter; raw.defaults.adapter = mockAdapter; }

api.interceptors.request.use((config) => {
  config._sentAt = performance.now(); // lets the server clock measure the round trip
  if (accessToken) config.headers.Authorization = `Bearer ${accessToken}`;
  return config;
});

let refreshing = null;
export function refreshAccessToken() {
  if (!refreshing) {
    refreshing = raw
      .post('/auth/refresh', null)
      .then((res) => { accessToken = res.data.accessToken; return accessToken; })
      .finally(() => { refreshing = null; });
  }
  return refreshing;
}

const NO_REFRESH = ['/auth/login', '/auth/register', '/auth/refresh', '/auth/forgot-password'];

api.interceptors.response.use(
  (res) => { noteResponse(res); return res; },
  async (error) => {
    const { config, response } = error;
    noteResponse(response);
    if (response?.status === 401 && config && !config._retried && !NO_REFRESH.includes(config.url)) {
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

const camel = (key) => (/^[A-Za-z_]\w*$/.test(key) ? key[0].toLowerCase() + key.slice(1) : null);

// The API answers with ProblemDetails whose `errors` is a list of { code, field, description }.
// `field` is only filled for validation errors (camelCase property name); every other error type has field = null.
// The default ASP.NET shape ({ Field: [messages] }) is understood too, e.g. for model-binding errors.
function readErrors(raw) {
  if (Array.isArray(raw)) {
    return raw
      .filter((e) => e && e.description)
      .map((e) => ({ code: e.code ?? '', field: e.field || null, description: String(e.description) }));
  }
  if (raw && typeof raw === 'object') {
    return Object.entries(raw).flatMap(([key, messages]) =>
      [].concat(messages).filter(Boolean).map((m) => ({ code: '', field: camel(key), description: String(m) })));
  }
  return [];
}

// Turns any API failure into something a form can render:
//   { status, message, fields, codes, errors }
//   - fields:  { fieldName: 'first message' } for validation errors, to show under each input
//   - message: everything that does not belong to an input (conflict, not found, no network...), to show once for the form
//   - codes:   every error code in the response, so callers can branch on e.g. 'Users.EmailNotUnique'
// options.codeFields: pins a non-validation error to an input, e.g. { 'Users.InvalidPassword': 'currentPassword' }
// options.knownFields: the inputs this form really has. A validation error for any other field falls back to `message`
//   so it is never silently lost.
export function parseApiError(error, { codeFields = {}, knownFields, fallback = 'Something went wrong. Try again.' } = {}) {
  const res = error?.response;
  const parsed = { status: res?.status ?? 0, message: '', fields: {}, codes: [], errors: [] };

  if (!res) { parsed.message = 'Cannot reach the server. Check your connection.'; return parsed; }
  if (res.status === 429) { parsed.message = 'Too many attempts. Wait a moment and try again.'; return parsed; }

  const data = res.data;
  const errors = readErrors(data?.errors);
  const general = [];

  for (const e of errors) {
    parsed.codes.push(e.code);
    const field = e.field ?? codeFields[e.code] ?? null;
    if (field && (!knownFields || knownFields.includes(field))) {
      if (!parsed.fields[field]) parsed.fields[field] = e.description;
    } else {
      general.push(e.description);
    }
  }
  parsed.errors = errors;

  if (general.length) parsed.message = general[0];
  else if (!errors.length) {
    if (data?.detail) parsed.message = data.detail;
    else if (data?.title) parsed.message = data.title;
    else if (res.status === 401) parsed.message = 'Your session has expired. Sign in again.';
    else if (res.status === 403) parsed.message = 'You are not allowed to do that.';
    else if (res.status === 404) parsed.message = 'Not found.';
    else parsed.message = fallback;
  }
  return parsed;
}

// One readable string, for places that only have room for a single message (toasts, lists, modals without inputs).
export function errorMessage(error, fallback = 'Something went wrong. Try again.') {
  const { message, fields } = parseApiError(error, { fallback });
  return message || Object.values(fields)[0] || fallback;
}

export default api;
