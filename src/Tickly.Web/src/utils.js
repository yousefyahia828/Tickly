import { serverNow } from './serverClock';

// The API returns UTC timestamps, sometimes without a trailing Z.
export const asUtc = (s) => (!s ? null : /Z|[+-]\d\d:?\d\d$/.test(s) ? s : `${s}Z`);

export const formatDate = (s) =>
  s ? new Date(asUtc(s)).toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' }) : '';

const pad = (n) => String(n).padStart(2, '0');
const localValue = (d) =>
  `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
// A moment `ms` from now, rounded UP to the minute: the picker drops the seconds,
// and rounding down would put the value earlier than what was asked for.
export const localInputAt = (ms, from = serverNow()) => localValue(new Date(Math.ceil((from + ms) / 60000) * 60000));
// ISO/UTC -> value for <input type="datetime-local"> (local time). No argument = tomorrow, same time.
export const toLocalInput = (s) => (s ? localValue(new Date(asUtc(s))) : localInputAt(24 * 3600 * 1000));

// Mirror of Todos / Scoring settings in appsettings.json, only used to warn early and to set the picker's `min`.
// The server stays the authority: it applies the same limits (with the same grace) on its side.
export const DUE_RULES = {
  minMs: 5 * 60 * 1000,
  toleranceMs: 30 * 1000,
  scoredMinMs: 6 * 3600 * 1000,
  scoredToleranceMs: 300 * 1000,
};
// The shortest time from now a due date may have (grace included), for scored or plain todos.
export const minDueFromNowMs = (scored) =>
  scored ? DUE_RULES.scoredMinMs - DUE_RULES.scoredToleranceMs : DUE_RULES.minMs - DUE_RULES.toleranceMs;
export const dueRuleMessage = (scored) =>
  scored ? 'Scored todos need a due date at least 6 hours from now.' : 'Due date must be at least 5 minutes from now.';
// <input type="datetime-local"> value -> ISO UTC string
export const fromLocalInput = (v) => (v ? new Date(v).toISOString() : null);

// ---- "Due in" helpers -------------------------------------------------------------------------
// The API accepts the due date as a date (dueOnUtc) or as a number of minutes from now (dueInMinutes).
export const MAX_DUE_MINUTES = 525600; // one year, same as Todos:MaxDueInMinutes
export const DUE_UNITS = [
  { id: 'm', label: 'min', minutes: 1 },
  { id: 'h', label: 'hours', minutes: 60 },
  { id: 'd', label: 'days', minutes: 1440 },
];
export const DUE_PRESETS = [
  { minutes: 30, label: '30 min' }, { minutes: 60, label: '1 h' }, { minutes: 120, label: '2 h' },
  { minutes: 180, label: '3 h' }, { minutes: 240, label: '4 h' }, { minutes: 360, label: '6 h' },
  { minutes: 720, label: '12 h' }, { minutes: 1440, label: '1 day' }, { minutes: 2880, label: '2 days' },
  { minutes: 10080, label: '1 week' },
];

// State of the due picker: mode 'in' (a preset or an amount + unit), 'at' (a date) or 'keep' (reopen only).
export const initialDue = ({ initial = null, allowKeep = false } = {}) => (
  allowKeep ? { mode: 'keep', preset: 1440, amount: '', unit: 'h', at: '' }
    : initial ? { mode: 'at', preset: null, amount: '', unit: 'h', at: toLocalInput(initial) }
      : { mode: 'in', preset: 1440, amount: '', unit: 'h', at: '' });

// Minutes of an "in" selection, or null when there is nothing (valid) to send yet.
export const dueMinutes = (due) => {
  if (due.preset != null) return due.preset;
  const amount = Number(String(due.amount).replace(',', '.'));
  if (!due.amount || !Number.isFinite(amount) || amount <= 0) return null;
  return Math.round(amount * (DUE_UNITS.find((u) => u.id === due.unit)?.minutes ?? 60));
};

// Same rule as the API (DueDateResolver): "in N minutes" lands on a whole minute. Up to 10 s past the minute are
// dropped, more rounds up to the next minute, so the due time shown has no hidden seconds.
const DUE_ROUNDING_GRACE_MS = 10_000;
export const roundDueToMinute = (ms) => Math.ceil((ms - DUE_ROUNDING_GRACE_MS) / 60000) * 60000;

// The moment the picker currently points at, as a timestamp (null if it points at nothing yet).
export const dueMoment = (due, from = serverNow()) => {
  if (due.mode === 'in') { const m = dueMinutes(due); return m == null ? null : roundDueToMinute(from + m * 60000); }
  if (due.mode === 'at') { const t = new Date(due.at).getTime(); return due.at && !Number.isNaN(t) ? t : null; }
  return null;
};

// A message when the picker cannot be sent, '' when it can. The server checks the same rules again.
export const validateDue = (due, scored, from = serverNow()) => {
  if (due.mode === 'keep') return '';
  if (due.mode === 'in') {
    const m = dueMinutes(due);
    if (m == null) return 'Choose how long from now it is due.';
    if (m > MAX_DUE_MINUTES) return 'The due date can be at most one year away.';
    return m * 60000 < minDueFromNowMs(scored) ? dueRuleMessage(scored) : '';
  }
  const t = dueMoment(due, from);
  if (t == null) return 'Pick a date and time.';
  return t < from + minDueFromNowMs(scored) ? dueRuleMessage(scored) : '';
};

// What goes into the request body. The API lists both fields, so both are always sent (null for the unused one).
export const dueToPayload = (due) => {
  if (due.mode === 'keep') return { dueOnUtc: null, dueInMinutes: null };
  if (due.mode === 'in') return { dueOnUtc: null, dueInMinutes: dueMinutes(due) };
  return { dueOnUtc: fromLocalInput(due.at), dueInMinutes: null };
};

// "in 45 min", "in 3 h 20 min", "in 2 d 4 h"
export const relativeIn = (ms) => {
  const total = Math.max(0, Math.round(ms / 60000));
  const d = Math.floor(total / 1440); const h = Math.floor((total % 1440) / 60); const m = total % 60;
  if (d > 0) return `in ${d} d${h ? ` ${h} h` : ''}`;
  if (h > 0) return `in ${h} h${m ? ` ${m} min` : ''}`;
  return `in ${m} min`;
};

export const statusLabel = (s) => (s === 'DueSoon' ? 'Due soon' : s);
export const timeAgo = (s) => {
  const diff = Math.max(0, serverNow() - new Date(asUtc(s)).getTime());
  const m = Math.floor(diff / 60000);
  if (m < 1) return 'just now';
  if (m < 60) return `${m} min ago`;
  const h = Math.floor(m / 60);
  if (h < 24) return `${h} h ago`;
  return `${Math.floor(h / 24)} d ago`;
};

const PRIORITY_NAMES = ['Low', 'Medium', 'High'];

// For todo.* notifications the API puts the whole todo in `body` as a JSON string.
// Turn it into a clean object; anything else is plain text.
export function readNotificationBody(n) {
  if (!n.body) return { todo: null, text: '' };
  if (String(n.type).startsWith('todo.')) {
    try {
      const raw = JSON.parse(n.body);
      if (raw && typeof raw === 'object') {
        const pick = (k) => raw[k] ?? raw[k[0].toUpperCase() + k.slice(1)];
        const title = pick('title');
        if (!title) return { todo: null, text: '' };
        const prio = pick('priority');
        return {
          todo: {
            title,
            description: pick('description') || '',
            priority: typeof prio === 'number' ? PRIORITY_NAMES[prio] : prio,
            dueOnUtc: pick('dueOnUtc') ?? pick('dueOn'),
          },
          text: '',
        };
      }
    } catch { /* not JSON: fall through to plain text */ }
  }
  return { todo: null, text: n.body };
}

const spell = (ms) => {
  const m = Math.round(Math.abs(ms) / 60000);
  if (m < 1) return 'a moment';
  if (m < 60) return `${m} min`;
  if (m < 1440) return `${Math.round(m / 60)} h`;
  return `${Math.round(m / 1440)} d`;
};
export const dueText = (s) => {
  if (!s) return '';
  const diff = new Date(asUtc(s)).getTime() - serverNow();
  return diff >= 0 ? `Due in ${spell(diff)}` : `Overdue by ${spell(diff)}`;
};

// Password strength in four 25% steps. Each kind of character adds a step (min 25% once
// something is typed); a password shorter than 8 characters is capped at 50%.
export function passwordStrength(pw) {
  const checks = [
    { key: 'len', label: '8+ characters', ok: pw.length >= 8 },
    { key: 'lower', label: 'lowercase', ok: /[a-z]/.test(pw) },
    { key: 'upper', label: 'UPPERCASE', ok: /[A-Z]/.test(pw) },
    { key: 'num', label: 'number', ok: /\d/.test(pw) },
    { key: 'sym', label: 'symbol', ok: /[^A-Za-z0-9]/.test(pw) },
  ];
  let steps = Math.max(1, checks.slice(1).filter((c) => c.ok).length);
  if (!checks[0].ok) steps = Math.min(steps, 2);
  return { steps, percent: steps * 25, label: ['', 'Weak', 'Fair', 'Good', 'Strong'][steps], checks };
}

// "in 2d 4h" / "overdue by 3h" for an open todo's due date.
// Same rules as the notification titles from the API: the time left is rounded up ("in 5m" until exactly 4m left),
// the time overdue is rounded down, and anything under a minute reads "less than a minute".
// The due instant itself counts as overdue (the overdue job uses due_on_utc <= now).
export function dueIn(s) {
  const diff = new Date(asUtc(s)).getTime() - serverNow();
  const late = diff <= 0;
  const abs = Math.abs(diff);
  const underAMinute = late ? abs < 60000 : diff <= 60000;
  const mins = late ? Math.floor(abs / 60000) : Math.ceil(abs / 60000);
  const d = Math.floor(mins / 1440), h = Math.floor((mins % 1440) / 60), m = mins % 60;
  const span = underAMinute ? 'less than a minute'
    : d ? `${d}d${h ? ` ${h}h` : ''}` : h ? `${h}h${m ? ` ${m}m` : ''}` : `${m}m`;
  return { late, text: late ? `overdue by ${span}` : `in ${span}`, soon: !late && diff < 24 * 3600 * 1000 };
}

// Applies a change announced by one notification list (the bell or the page) to another list's items, so both
// always show the same state. Applying the same change twice is harmless.
export function applyNotificationChange(items, change) {
  switch (change.type) {
    case 'read': return items.map((x) => (change.ids.includes(x.id) ? { ...x, isRead: true } : x));
    case 'readAll': return items.map((x) => ({ ...x, isRead: true }));
    case 'remove': return items.filter((x) => !change.ids.includes(x.id));
    case 'clear': return [];
    default: return items;
  }
}

// A 404 on delete/dismiss/revoke means the thing is already gone, which is the outcome the user asked for.
export const isNotFound = (error) => error?.response?.status === 404;
