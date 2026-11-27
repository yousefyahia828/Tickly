import axios from 'axios';
import mockAdapter from './mock';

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
  (res) => res,
  async (error) => {
    const { config, response } = error;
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

// Turns an ASP.NET ProblemDetails / validation response into one readable string.
export function errorMessage(error, fallback = 'Something went wrong. Try again.') {
  const res = error?.response;
  if (!res) return 'Cannot reach the server. Check your connection.';
  if (res.status === 429) return 'Too many attempts. Wait a moment and try again.';
  const data = res.data;
  if (data?.errors && typeof data.errors === 'object') {
    const first = Object.values(data.errors).flat()[0];
    if (first) return String(first);
  }
  if (data?.detail) return data.detail;
  if (data?.title) return data.title;
  if (res.status === 401) return 'Your session has expired. Sign in again.';
  if (res.status === 403) return 'You are not allowed to do that.';
  if (res.status === 404) return 'Not found.';
  return fallback;
}

export default api;
