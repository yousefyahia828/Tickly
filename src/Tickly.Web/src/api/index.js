import api from './client';

const data = (res) => res.data;

// Priority is sent as an int and returned as a string. Order assumed from the API enum (Low, Medium, High).
export const PRIORITIES = ['Low', 'Medium', 'High'];
export const priorityToInt = (name) => Math.max(0, PRIORITIES.indexOf(name));
export const PRIORITY_OPTIONS = [
  { value: 'Low', label: 'Low', tone: 'green' },
  { value: 'Medium', label: 'Medium', tone: 'amber' },
  { value: 'High', label: 'High', tone: 'red' },
];

// ChangePassword.Request.RevokeOtherSessions on the API (camelCased by System.Text.Json).
export const REVOKE_OTHER_SESSIONS_FIELD = 'revokeOtherSessions';

export const authApi = {
  logout: () => api.post('/auth/logout'),
  login: (email, password) => api.post('/auth/login', { email, password }).then(data),
  register: (body) => api.post('/auth/register', body).then(data),
  requestEmailVerification: () => api.post('/auth/request-email-verification'),
  forgotPassword: (email) => api.post('/auth/forgot-password', { email }),
  resetPassword: (userId, tokenId, body) =>
    api.post(`/auth/reset-password/${userId}/${tokenId}`, body),
};

export const usersApi = {
  me: () => api.get('/users/me').then(data),
  changeName: (body) => api.put('/users/change-username', body),
  changePassword: (body) => api.put('/users/change-password', body),
  requestEmailChange: (newEmail) => api.post('/users/request-email-change', { newEmail }),
  cancelEmailChange: () => api.post('/users/cancel-email-change'),
  requestEmailChangeVerification: () => api.post('/users/request-email-change-verification'),
  deleteAccount: (password) => api.post('/users/delete-account', { password }),
  sessions: () => api.get('/users/sessions').then(data),
  revokeSession: (id) => api.delete(`/users/sessions/${id}`),
  revokeOtherSessions: () => api.post('/users/sessions/revoke-others').then(data),
};

const clean = (params) =>
  Object.fromEntries(Object.entries(params).filter(([, v]) => v !== '' && v != null));

export const todosApi = {
  list: (params) => api.get('/todos', { params: clean(params) }).then(data),
  dashboard: (previewSize = 5) => api.get('/todos/dashboard', { params: { previewSize } }).then(data),
  get: (id) => api.get(`/todos/${id}`).then(data),
  create: (body) => api.post('/todos/create', body).then(data),
  update: (id, body) => api.put(`/todos/${id}`, body),
  changePriority: (id, priority) => api.put(`/todos/${id}/priority`, { priority }),
  remove: (id) => api.delete(`/todos/${id}`),
  complete: (id) => api.post(`/todos/${id}/complete`),
  // `due` is { dueOnUtc, dueInMinutes }: one of them set, or both null on reopen to keep the old date
  reopen: (id, due = { dueOnUtc: null, dueInMinutes: null }) => api.post(`/todos/${id}/reopen`, due),
  reschedule: (id, due) => api.put(`/todos/${id}/due-date`, due),
  clearCompleted: () => api.post('/todos/clear-completed').then(data),
};

export const progressApi = {
  get: () => api.get('/progress').then(data),
  history: (params) => api.get('/progress/history', { params: clean(params) }).then(data),
  clearHistory: () => api.post('/progress/history/clear').then(data),
  // A day is a range of instants: [fromUtc, toUtc)
  clearHistoryByDay: (fromUtc, toUtc) => api.post('/progress/history/clear-by-day', { fromUtc, toUtc }).then(data),
  clearSelectedHistory: (ids) => api.post('/progress/history/clear-selected', { ids }).then(data),
};

export const FOCUS_MINUTES = [15, 25, 45, 60];
export const DEFAULT_FOCUS_MINUTES = 25;

// Focus (pomodoro) sessions. One running session per user, then a break the API will not let you skip.
export const pomodoroApi = {
  current: () => api.get('/pomodoro/current').then(data),
  start: (todoItemId, focusMinutes) => api.post('/pomodoro/sessions', { todoItemId, focusMinutes }).then(data),
  complete: (id) => api.post(`/pomodoro/sessions/${id}/complete`),
  cancel: (id) => api.post(`/pomodoro/sessions/${id}/cancel`),
  history: (params) => api.get('/pomodoro/sessions', { params: clean(params) }).then(data),
};
export const notificationsApi = {
  list: (params) => api.get('/notifications', { params: clean(params) }).then(data),
  unreadCount: () => api.get('/notifications/unread-count').then(data),
  read: (id) => api.post(`/notifications/${id}/read`),
  readAll: () => api.post('/notifications/read-all').then(data),
  dismiss: (id) => api.delete(`/notifications/${id}`),
  clear: () => api.post('/notifications/clear').then(data),
  clearSelected: (ids) => api.post('/notifications/clear-selected', { ids }).then(data),
  // A day is a range of instants: [fromUtc, toUtc)
  clearByDay: (fromUtc, toUtc) => api.post('/notifications/clear-by-day', { fromUtc, toUtc }).then(data),
};
