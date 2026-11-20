// The API returns UTC timestamps, sometimes without a trailing Z.
export const asUtc = (s) => (!s ? null : /Z|[+-]\d\d:?\d\d$/.test(s) ? s : `${s}Z`);

export const formatDate = (s) =>
  s ? new Date(asUtc(s)).toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' }) : '';

const pad = (n) => String(n).padStart(2, '0');
// ISO/UTC -> value for <input type="datetime-local"> (local time)
export const toLocalInput = (s) => {
  const d = s ? new Date(asUtc(s)) : new Date(Date.now() + 24 * 3600 * 1000);
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
};
// <input type="datetime-local"> value -> ISO UTC string
export const fromLocalInput = (v) => (v ? new Date(v).toISOString() : null);

export const statusLabel = (s) => (s === 'DueSoon' ? 'Due soon' : s);
export const timeAgo = (s) => {
  const diff = Math.max(0, Date.now() - new Date(asUtc(s)).getTime());
  const m = Math.floor(diff / 60000);
  if (m < 1) return 'just now';
  if (m < 60) return `${m} min ago`;
  const h = Math.floor(m / 60);
  if (h < 24) return `${h} h ago`;
  return `${Math.floor(h / 24)} d ago`;
};
