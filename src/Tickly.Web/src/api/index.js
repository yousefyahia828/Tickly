import api from './client';

const data = (res) => res.data;

// Priority is sent as an int and returned as a string. Order assumed from the API enum (Low, Medium, High).
export const PRIORITIES = ['Low', 'Medium', 'High'];
export const priorityToInt = (name) => Math.max(0, PRIORITIES.indexOf(name));

// The spec declares this endpoint as GET with a JSON body, which browsers cannot send.
// Switch RESET_PASSWORD_METHOD to 'get' only if the backend keeps it that way and reads query/route values.
const RESET_PASSWORD_METHOD = 'post';

export const authApi = {
  login: (email, password) => api.post('/auth/login', { email, password }).then(data),
  register: (body) => api.post('/auth/register', body).then(data),
  requestEmailVerification: () => api.post('/auth/request-email-verification'),
  forgotPassword: (email) => api.post('/auth/forgot-password', { email }),
  resetPassword: (userId, tokenId, body) =>
    api.request({ method: RESET_PASSWORD_METHOD, url: `/auth/reset-password/${userId}/${tokenId}`, data: body }),
  verifyEmail: (userId, tokenId) => api.get(`/auth/verify-email/${userId}/${tokenId}`),
};

export const usersApi = {
  me: () => api.get('/users/me').then(data),
  changeName: (body) => api.put('/users/change-username', body),
  changePassword: (body) => api.put('/users/change-password', body),
  requestEmailChange: (newEmail) => api.post('/users/request-email-change', { newEmail }),
  cancelEmailChange: () => api.post('/users/cancel-email-change'),
  requestEmailChangeVerification: () => api.post('/users/request-email-change-verification'),
  verifyEmailChange: (userId, tokenId) => api.get(`/users/verify-email-change/${userId}/${tokenId}`),
};

const clean = (params) =>
  Object.fromEntries(Object.entries(params).filter(([, v]) => v !== '' && v != null));

export const todosApi = {
  list: (params) => api.get('/todos', { params: clean(params) }).then(data),
  dashboard: (previewSize = 5) => api.get('/todos/dashboard', { params: { previewSize } }).then(data),
  get: (id) => api.get(`/todos/${id}`).then(data),
  create: (body) => api.post('/todos/create', body).then(data),
  update: (id, body) => api.put(`/todos/${id}`, body),
  remove: (id) => api.delete(`/todos/${id}`),
  complete: (id) => api.post(`/todos/${id}/complete`),
  reopen: (id, dueOnUtc = null) => api.post(`/todos/${id}/reopen`, { dueOnUtc }),
  reschedule: (id, dueOnUtc) => api.put(`/todos/${id}/due-date`, { dueOnUtc }),
};

export const progressApi = { get: () => api.get('/progress').then(data) };

export const notificationsApi = {
  list: (params) => api.get('/notifications', { params: clean(params) }).then(data),
  unreadCount: () => api.get('/notifications/unread-count').then(data),
  read: (id) => api.post(`/notifications/${id}/read`),
  readAll: () => api.post('/notifications/read-all').then(data),
};
