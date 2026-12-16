import { AxiosError } from 'axios';

// In-browser fake of the Tickly API, used when VITE_USE_MOCK=true. It is an axios adapter,
// so every request in the app goes through it exactly like a real HTTP call. Data lives in
// localStorage (clear the "tickly-mock-db-v1" key to reset the demo).

export const DEMO = { email: 'demo@tickly.app', password: 'Demo1234!' };
export const mockEvents = new EventTarget(); // stands in for the SignalR messages

const KEY = 'tickly-mock-db-v1';
const REFRESH_KEY = 'tickly-mock-refresh';
const DELAY = 250;
const H = 3600e3;
const D = 24 * H;
const PRIORITIES = ['Low', 'Medium', 'High'];

const memory = new Map();
const ls = {
  get: (k) => { try { return localStorage.getItem(k); } catch { return memory.get(k) ?? null; } },
  set: (k, v) => { try { localStorage.setItem(k, v); } catch { memory.set(k, v); } },
  remove: (k) => { try { localStorage.removeItem(k); } catch { memory.delete(k); } },
};

const uid = () => crypto.randomUUID();
const iso = (offsetMs = 0) => new Date(Date.now() + offsetMs).toISOString();

class Fail extends Error {
  constructor(status, title, detail, errors) { super(title); Object.assign(this, { status, title, detail, errors }); }
  // Same shape as the real API (CustomResults): errors is a list of { code, field, description };
  // field is only set for validation errors.
  problem() {
    const errors = this.errors
      ? Object.entries(this.errors).flatMap(([field, msgs]) => msgs.map((description) => ({ code: field, field, description })))
      : [{ code: this.title.includes('.') ? this.title : this.title.replace(/\W+/g, ''), field: null, description: this.detail }];
    return { status: this.status, title: this.title, errors };
  }
}
const ok = (data) => ({ status: 200, data });
const none = () => ({ status: 204, data: '' });

// ---------- model helpers ----------
const levelOf = (points) => Math.floor(points / 100) + 1;
const maxActive = (level) => 8 + (level - 1) * 2;
const statusOf = (t) => {
  if (t.completedOnUtc) return 'Completed';
  const left = new Date(t.dueOnUtc).getTime() - Date.now();
  return left < 0 ? 'Overdue' : left < D ? 'DueSoon' : 'Pending';
};
const toTodo = (t) => ({
  id: t.id, title: t.title, description: t.description, priority: t.priority, status: statusOf(t),
  dueOnUtc: t.dueOnUtc, isCompleted: Boolean(t.completedOnUtc), completedOnUtc: t.completedOnUtc,
  isScored: t.isScored, createdOnUtc: t.createdOnUtc,
});
const toMe = (u) => ({
  id: u.id, firstName: u.firstName, lastName: u.lastName, fullName: `${u.firstName} ${u.lastName}`.trim(),
  email: u.email, emailVerified: u.emailVerified, pendingEmail: u.pendingEmail,
});
const toNotification = ({ userId, ...n }) => n; // eslint-disable-line no-unused-vars

function seedFor(user) {
  const mk = (title, description, priority, dueMs, extra = {}) => ({
    id: uid(), userId: user.id, title, description, priority, dueOnUtc: iso(dueMs),
    createdOnUtc: iso(-2 * D), completedOnUtc: null, isScored: true, ...extra,
  });
  const todos = [
    mk('Finish the project report', 'Summarize the Q4 results for the team.', 'High', -5 * H),
    mk('Reply to the client email', '', 'Medium', -26 * H),
    mk('Prepare Monday slides', 'Add the new charts.', 'High', 6 * H),
    mk('Book the dentist', '', 'Low', 18 * H),
    mk('Plan the weekend trip', 'Hotel, train tickets and route.', 'Medium', 3 * D),
    mk('Clean up the inbox', '', 'Low', 5 * D),
    mk('Renew the gym membership', '', 'Low', -3 * D, { completedOnUtc: iso(-4 * D) }),
  ];
  const note = (type, title, todo, minutesAgo, isRead = false) => ({
    id: uid(), userId: user.id, type, title, body: JSON.stringify(toTodo(todo)),
    subjectId: todo.id, subjectType: 'todo', isRead, createdOnUtc: iso(-minutesAgo * 60000),
  });
  const notifications = [
    note('todo.overdue', 'Todo overdue', todos[0], 120),
    note('todo.duesoon', 'Todo due soon', todos[2], 35),
    { id: uid(), userId: user.id, type: 'progress.levelup', title: 'Level up!',
      body: `Your active todo limit is now ${maxActive(2)}.`, subjectId: null, subjectType: 'progress',
      isRead: true, createdOnUtc: iso(-2 * D) },
  ];
  return { todos, notifications };
}

function createDb() {
  const demo = { id: uid(), firstName: 'Demo', lastName: 'User', email: DEMO.email, password: DEMO.password, emailVerified: false, pendingEmail: null, points: 120 };
  const { todos, notifications } = seedFor(demo);
  return { users: [demo], todos, notifications };
}

let db = null;
function getDb() {
  if (db) return db;
  try { db = JSON.parse(ls.get(KEY)); } catch { db = null; }
  if (!db?.users) { db = createDb(); save(); }
  return db;
}
function save() { ls.set(KEY, JSON.stringify(db)); }

const emit = (name, detail) => mockEvents.dispatchEvent(new CustomEvent(name, { detail }));
function push(user, partial) {
  const n = { id: uid(), userId: user.id, subjectId: null, subjectType: null, body: null, isRead: false, createdOnUtc: iso(), ...partial };
  getDb().notifications.push(n);
  save();
  emit('notification.created', toNotification(n));
  return n;
}

// Used by the realtime bridge to demo a live push a few seconds after opening the app.
export function pushDemoNotification() {
  const d = getDb();
  const id = ls.get(REFRESH_KEY);
  const user = d.users.find((u) => u.id === id);
  if (!user) return;
  const todo = d.todos.find((t) => t.userId === user.id && !t.completedOnUtc && statusOf(t) === 'Pending');
  if (!todo) return;
  push(user, { type: 'todo.duesoon', title: 'Todo due soon', body: JSON.stringify(toTodo(todo)), subjectId: todo.id, subjectType: 'todo' });
}

// ---------- request context ----------
function currentUser(config) {
  const h = config.headers;
  const raw = String(h?.get?.('Authorization') ?? h?.Authorization ?? '');
  const id = /^Bearer mock\.(.+)$/.exec(raw)?.[1];
  const user = getDb().users.find((u) => u.id === id);
  if (!user) throw new Fail(401, 'Unauthorized', 'You need to sign in.');
  return user;
}
const owned = (user, id) => {
  const t = getDb().todos.find((x) => x.id === id && x.userId === user.id);
  if (!t) throw new Fail(404, 'Todo not found', 'This todo does not exist.');
  return t;
};
const required = (cond, field, message) => {
  if (!cond) throw new Fail(400, 'Validation failed', message, { [field]: [message] });
};
const invalid = (field, message) => { throw new Fail(400, 'Validation failed', message, { [field]: [message] }); };
// The API takes the due date as a date (dueOnUtc) or as minutes from now (dueInMinutes), never both.
const resolveDue = (body, { required: mustHave = true } = {}) => {
  const hasDate = Boolean(body.dueOnUtc);
  const hasMinutes = body.dueInMinutes != null;
  if (hasDate && hasMinutes) invalid('dueInMinutes', 'Provide either dueOnUtc or dueInMinutes, not both.');
  if (hasMinutes) {
    const minutes = Number(body.dueInMinutes);
    if (!Number.isInteger(minutes) || minutes < 1 || minutes > 525600) invalid('dueInMinutes', 'dueInMinutes must be between 1 and 525600.');
    return iso(minutes * 60000);
  }
  if (!hasDate && mustHave) invalid('dueOnUtc', 'Provide either dueOnUtc or dueInMinutes.');
  return body.dueOnUtc ?? null;
};
// A day is a range of instants, at most 25 hours long (a daylight saving day).
const dayRange = (body) => {
  const from = new Date(body.fromUtc); const to = new Date(body.toUtc);
  if (!(to > from)) invalid('toUtc', 'The end of the day must be after its start.');
  if (to - from > 25 * H) invalid('toUtc', "The range can't be longer than one day.");
  return [from, to];
};
const historyOf = (user) => {
  const db = getDb();
  if (!db.history) {
    const entry = (offset, points, description, todoTitle, type = 'todo.completed') =>
      ({ id: uid(), userId: user.id, type, points, description, todoTitle, createdOnUtc: iso(offset) });
    db.history = [
      entry(-2 * H, 35, 'Completed before the due date', 'Prepare Monday slides'),
      entry(-5 * H, 20, 'Completed before the due date', 'Book the dentist'),
      entry(-9 * H, -15, 'Became overdue', 'Pay the electricity bill', 'todo.overdue'),
      entry(-26 * H, 56, 'Completed before the due date', 'Pomodoro session notes'),
      entry(-30 * H, 18, 'Completed on the due date', 'Send the weekly report'),
      entry(-50 * H, 58, 'Completed before the due date', 'Adapt to your new keyboard'),
    ];
  }
  return db.history.filter((e) => e.userId === user.id).sort((a, b) => new Date(b.createdOnUtc) - new Date(a.createdOnUtc));
};
const activeCount = (user) => getDb().todos.filter((t) => t.userId === user.id && !t.completedOnUtc).length;
const assertSlot = (user) => {
  const max = maxActive(levelOf(user.points));
  if (activeCount(user) >= max) throw new Fail(409, 'Active todo limit reached', `You can have up to ${max} active todos. Complete one to add another.`);
};
const emailTaken = (email, exceptId) => getDb().users.some((u) => u.email.toLowerCase() === email.toLowerCase() && u.id !== exceptId);

// ---------- pomodoro ----------
// Same rules as the API: one running session per user, a break after a completed one, no early complete.
const FOCUS = { min: 1, max: 180, breakMs: 5 * 60e3, toleranceMs: 5000 };
const sessionsOf = (user) => { const d = getDb(); d.sessions ??= []; return d.sessions.filter((s) => s.userId === user.id); };
const focusEndOf = (s) => new Date(s.startedOnUtc).getTime() + s.focusMs;
// The real API completes finished sessions with a background job; the demo does it on every request.
const settleSessions = (user) => {
  const now = Date.now();
  sessionsOf(user).forEach((s) => {
    if (s.status !== 'Running' || now < focusEndOf(s)) return;
    s.status = 'Completed';
    s.endedOnUtc = new Date(focusEndOf(s)).toISOString();
    s.breakEndsOnUtc = new Date(focusEndOf(s) + FOCUS.breakMs).toISOString();
  });
  save();
};
const lastBreakEnd = (user) => Math.max(0, ...sessionsOf(user).filter((s) => s.breakEndsOnUtc).map((s) => new Date(s.breakEndsOnUtc).getTime()));
const sessionOf = (user, id) => {
  const s = sessionsOf(user).find((x) => x.id === id);
  if (!s) throw new Fail(404, 'PomodoroSession.NotFound', 'This focus session does not exist.');
  return s;
};

// ---------- sessions (signed-in devices) ----------
const CURRENT_SESSION = 'this-device';
function deviceSessions(user) {
  const d = getDb();
  d.sessions ??= {};
  if (!d.sessions[user.id]) {
    d.sessions[user.id] = [
      { id: CURRENT_SESSION, deviceName: 'Chrome on Windows', ipAddress: '203.0.113.24', createdOnUtc: iso(-2 * H) },
      { id: uid(), deviceName: 'Safari on iOS', ipAddress: '198.51.100.12', createdOnUtc: iso(-3 * D), lastUsedOnUtc: iso(-25 * 60e3) },
      { id: uid(), deviceName: 'Firefox on Linux', ipAddress: '192.0.2.77', createdOnUtc: iso(-6 * D), lastUsedOnUtc: iso(-2 * H) },
      { id: uid(), deviceName: 'Edge on Windows', ipAddress: '203.0.113.90', createdOnUtc: iso(-1 * D), lastUsedOnUtc: iso(-3 * 60e3) },
      { id: uid(), deviceName: 'Chrome on Android', ipAddress: '198.51.100.201', createdOnUtc: iso(-4 * D), lastUsedOnUtc: iso(-26 * H) },
      { id: uid(), deviceName: 'Safari on macOS', ipAddress: '192.0.2.5', createdOnUtc: iso(-5 * D), lastUsedOnUtc: iso(-4 * D) },
      { id: uid(), deviceName: 'Unknown device', ipAddress: null, createdOnUtc: iso(-6 * D) },
    ];
    save();
  }
  return d.sessions[user.id];
}
// ---------- routes ----------
const routes = [
  // auth
  ['post', /^\/auth\/register$/, ({ body }) => {
    required(/^\S+@\S+\.\S+$/.test(body.email ?? ''), 'email', 'Enter a valid email address.');
    required((body.password ?? '').length >= 8, 'password', 'Password must be at least 8 characters.');
    required(body.firstName?.trim() && body.lastName?.trim(), 'firstName', 'First and last name are required.');
    if (emailTaken(body.email)) throw new Fail(409, 'Email already in use', 'An account with this email already exists.');
    const user = { id: uid(), firstName: body.firstName.trim(), lastName: body.lastName.trim(), email: body.email.trim(), password: body.password, emailVerified: false, pendingEmail: null, points: 0 };
    const { todos, notifications } = seedFor(user);
    getDb().users.push(user); getDb().todos.push(...todos.slice(0, 6)); getDb().notifications.push(...notifications.slice(0, 2));
    save();
    return ok(user.id);
  }],
  ['post', /^\/auth\/login$/, ({ body }) => {
    const user = getDb().users.find((u) => u.email.toLowerCase() === String(body.email ?? '').toLowerCase() && u.password === body.password);
    if (!user) throw new Fail(401, 'Invalid credentials', 'The email or password is incorrect.');
    ls.set(REFRESH_KEY, user.id);
    return ok({ accessToken: `mock.${user.id}` });
  }],
  ['post', /^\/auth\/refresh$/, () => {
    const user = getDb().users.find((u) => u.id === ls.get(REFRESH_KEY));
    if (!user) throw new Fail(401, 'Unauthorized', 'No active session.');
    return ok({ accessToken: `mock.${user.id}` });
  }],
  ['post', /^\/auth\/logout$/, () => { ls.remove(REFRESH_KEY); return none(); }],
  ['post', /^\/auth\/forgot-password$/, () => none()],
  ['post', /^\/auth\/reset-password\/[^/]+\/[^/]+$/, ({ body }) => {
    required((body.password ?? '').length >= 8, 'password', 'Password must be at least 8 characters.');
    required(body.password === body.confirmPassword, 'confirmPassword', 'Passwords do not match.');
    return none();
  }],
  ['post', /^\/auth\/request-email-verification$/, ({ config }) => {
    const user = currentUser(config);
    if (user.emailVerified) throw new Fail(409, 'Already verified', 'Your email is already verified.');
    // Demo: pretend the person opened the link a few seconds later.
    setTimeout(() => {
      user.emailVerified = true; save();
      emit('email.verified');
    }, 5000);
    return none();
  }],

  // users
  ['get', /^\/users\/me$/, ({ config }) => ok(toMe(currentUser(config)))],
  ['get', /^\/users\/sessions$/, ({ config }) => ok(deviceSessions(currentUser(config)).map((s) => ({
    ...s,
    lastUsedOnUtc: s.id === CURRENT_SESSION ? iso() : (s.lastUsedOnUtc ?? s.createdOnUtc),
    isCurrent: s.id === CURRENT_SESSION,
  })))],
  ['post', /^\/users\/sessions\/revoke-others$/, ({ config }) => {
    const user = currentUser(config);
    const all = deviceSessions(user);
    const kept = all.filter((s) => s.id === CURRENT_SESSION);
    getDb().sessions[user.id] = kept; save();
    return ok({ count: all.length - kept.length });
  }],
  ['delete', /^\/users\/sessions\/([^/]+)$/, ({ config, match }) => {
    const user = currentUser(config);
    const id = decodeURIComponent(match[1]);
    if (id === CURRENT_SESSION) throw new Fail(409, 'Users.CannotRevokeCurrentSession', 'The current session cannot be signed out from here. Use Sign out instead.');
    const all = deviceSessions(user);
    if (!all.some((s) => s.id === id)) throw new Fail(404, 'Users.SessionNotFound', 'No session was found with this ID.');
    getDb().sessions[user.id] = all.filter((s) => s.id !== id); save();
    return none();
  }],
  ['put', /^\/users\/change-username$/, ({ config, body }) => {
    const user = currentUser(config);
    required(body.firstName?.trim() && body.lastName?.trim(), 'firstName', 'First and last name are required.');
    Object.assign(user, { firstName: body.firstName.trim(), lastName: body.lastName.trim() }); save();
    return none();
  }],
  ['put', /^\/users\/change-password$/, ({ config, body }) => {
    const user = currentUser(config);
    if (body.currentPassword !== user.password) throw new Fail(400, 'Users.InvalidPassword', 'The current password is incorrect.'); // Error.Failure: 400 with no field
    required((body.newPassword ?? '').length >= 8, 'newPassword', 'Password must be at least 8 characters.');
    required(body.newPassword === body.confirmNewPassword, 'confirmNewPassword', 'Passwords do not match.');
    user.password = body.newPassword;
    if (body.revokeOtherSessions) user.sessionsRevokedAt = iso(); // demo: nothing else to sign out
    save();
    return none();
  }],
  ['post', /^\/users\/delete-account$/, ({ config, body }) => {
    const user = currentUser(config);
    required((body.password ?? '').length > 0, 'password', 'Password is required');
    // Real API: Users.InvalidPassword is Error.Forbidden, so 403 with no field.
    if (body.password !== user.password) throw new Fail(403, 'Users.InvalidPassword', 'The provided password is incorrect.');
    const d = getDb();
    d.users = d.users.filter((u) => u.id !== user.id);
    d.todos = d.todos.filter((t) => t.userId !== user.id);
    d.notifications = d.notifications.filter((n) => n.userId !== user.id);
    ls.remove(REFRESH_KEY);
    save();
    return none();
  }],
  ['post', /^\/users\/request-email-change$/, ({ config, body }) => {
    const user = currentUser(config);
    required(/^\S+@\S+\.\S+$/.test(body.newEmail ?? ''), 'newEmail', 'Enter a valid email address.');
    if (emailTaken(body.newEmail, user.id)) throw new Fail(409, 'Email already in use', 'An account with this email already exists.');
    user.pendingEmail = body.newEmail.trim(); save();
    // Demo: pretend the new address was confirmed a few seconds later.
    const target = user.pendingEmail;
    setTimeout(() => {
      if (user.pendingEmail !== target) return; // cancelled meanwhile
      Object.assign(user, { email: target, pendingEmail: null }); save();
      emit('pending-email.verified');
    }, 6000);
    return none();
  }],
  ['post', /^\/users\/cancel-email-change$/, ({ config }) => { const u = currentUser(config); u.pendingEmail = null; save(); return none(); }],
  ['post', /^\/users\/request-email-change-verification$/, ({ config }) => {
    if (!currentUser(config).pendingEmail) throw new Fail(409, 'No pending change', 'There is no email change to confirm.');
    return none();
  }],

  // progress
  ['get', /^\/progress$/, ({ config }) => {
    const user = currentUser(config);
    const level = levelOf(user.points);
    return ok({ level, points: user.points, nextLevel: level + 1, pointsToNextLevel: level * 100 - user.points, activeTodos: activeCount(user), maxActiveTodos: maxActive(level), completionsToday: 3, fullPointsPerDay: 5, dailyPointsRatio: 1 });
  }],

  // todos
  ['get', /^\/todos\/dashboard$/, ({ config, params }) => {
    const user = currentUser(config);
    const size = Number(params.previewSize) || 5;
    const mine = getDb().todos.filter((t) => t.userId === user.id && !t.completedOnUtc).sort((a, b) => new Date(a.dueOnUtc) - new Date(b.dueOnUtc));
    const section = (status) => { const all = mine.filter((t) => statusOf(t) === status); return { total: all.length, items: all.slice(0, size).map(toTodo) }; };
    return ok({ overdue: section('Overdue'), dueSoon: section('DueSoon'), pending: section('Pending') });
  }],
  ['get', /^\/todos$/, ({ config, params }) => {
    const user = currentUser(config);
    const q = String(params.searchTerms ?? '').trim().toLowerCase();
    let list = getDb().todos.filter((t) => t.userId === user.id);
    if (q) list = list.filter((t) => `${t.title} ${t.description}`.toLowerCase().includes(q));
    if (params.status) list = list.filter((t) => (params.status === 'Active' ? !t.completedOnUtc : statusOf(t) === params.status));
    if (params.priority) list = list.filter((t) => t.priority === params.priority);
    if (params.dueFromUtc) list = list.filter((t) => new Date(t.dueOnUtc) >= new Date(params.dueFromUtc));
    if (params.dueToUtc) list = list.filter((t) => new Date(t.dueOnUtc) < new Date(params.dueToUtc));
    if (params.isScored === true || params.isScored === 'true') list = list.filter((t) => t.isScored !== false);
    if (params.isScored === false || params.isScored === 'false') list = list.filter((t) => t.isScored === false);
    const dir = params.sortDirection === 'Desc' ? -1 : 1;
    const key = { Priority: (t) => PRIORITIES.indexOf(t.priority), CreatedOn: (t) => new Date(t.createdOnUtc).getTime() }[params.sortBy] ?? ((t) => new Date(t.dueOnUtc).getTime());
    // Same rules as the API: active first. Default order = active by due date, completed by most recently completed.
    list.sort((a, b) => (Boolean(a.completedOnUtc) - Boolean(b.completedOnUtc))
      || (params.sortBy ? (key(a) - key(b)) * dir
        : a.completedOnUtc ? new Date(b.completedOnUtc) - new Date(a.completedOnUtc) : new Date(a.dueOnUtc) - new Date(b.dueOnUtc)));
    const pageSize = Number(params.pageSize) || 10;
    const page = Math.max(1, Number(params.page) || 1);
    return ok({ items: list.slice((page - 1) * pageSize, page * pageSize).map(toTodo), page, pageSize, totalCount: list.length, hasNextPage: page * pageSize < list.length, hasPreviousPage: page > 1 });
  }],
  ['get', /^\/todos\/([^/]+)$/, ({ config, match }) => ok(toTodo(owned(currentUser(config), match[1])))],
  ['post', /^\/todos\/clear-completed$/, ({ config }) => {
    const user = currentUser(config);
    const done = getDb().todos.filter((t) => t.userId === user.id && t.completedOnUtc);
    getDb().todos = getDb().todos.filter((t) => !done.includes(t)); save();
    return ok({ deletedCount: done.length, skippedCount: 0 });
  }],
  ['post', /^\/todos\/create$/, ({ config, body }) => {
    const user = currentUser(config);
    required(body.title?.trim(), 'title', 'Title is required.');
    const dueOnUtc = resolveDue(body);
    assertSlot(user);
    const todo = { id: uid(), userId: user.id, title: body.title.trim(), description: body.description ?? '', priority: PRIORITIES[body.priority] ?? 'Medium', dueOnUtc, createdOnUtc: iso(), completedOnUtc: null, isScored: body.isScored !== false };
    getDb().todos.push(todo); save();
    return ok(todo.id);
  }],
  ['put', /^\/todos\/([^/]+)\/due-date$/, ({ config, match, body }) => {
    const t = owned(currentUser(config), match[1]);
    const dueOnUtc = resolveDue(body);
    if (t.completedOnUtc) throw new Fail(409, 'Todo.CompletedUseReopen', 'This todo is completed. Reopen it to give it a new due date.');
    if (t.isScored) throw new Fail(403, 'Todo.ScoredTodoIsLocked', 'This scored todo is locked until it is completed and its points are recorded.');
    t.dueOnUtc = dueOnUtc; save();
    return none();
  }],
  ['put', /^\/todos\/([^/]+)\/priority$/, ({ config, match, body }) => {
    const t = owned(currentUser(config), match[1]);
    required(body.priority >= 0 && body.priority < PRIORITIES.length, 'priority', 'Priority is not valid');
    if (t.isScored && !t.completedOnUtc) throw new Fail(403, 'Todo.ScoredTodoIsLocked', 'This scored todo is locked until it is completed and its points are recorded.');
    t.priority = PRIORITIES[body.priority]; save();
    return none();
  }],
  ['put', /^\/todos\/([^/]+)$/, ({ config, match, body }) => {
    const t = owned(currentUser(config), match[1]);
    if (body.title != null) { required(body.title.trim(), 'title', 'Title is required.'); t.title = body.title.trim(); }
    if (body.description != null) t.description = body.description;
    save();
    return none();
  }],
  ['delete', /^\/todos\/([^/]+)$/, ({ config, match }) => {
    const user = currentUser(config);
    const t = owned(user, match[1]);
    getDb().todos = getDb().todos.filter((x) => x !== t); save();
    return none();
  }],
  ['post', /^\/todos\/([^/]+)\/complete$/, ({ config, match }) => {
    const user = currentUser(config);
    const t = owned(user, match[1]);
    if (t.completedOnUtc) throw new Fail(409, 'Already completed', 'This todo is already completed.');
    t.completedOnUtc = iso();
    if (t.isScored) {
      const before = levelOf(user.points);
      const gained = (PRIORITIES.indexOf(t.priority) + 1) * 10;
      user.points += gained;
      const after = levelOf(user.points);
      emit('progress.changed', { points: user.points, level: after, difference: gained });
      if (after > before) {
        push(user, { type: 'progress.levelup', title: 'Level up!', body: `Your active todo limit is now ${maxActive(after)}.`, subjectType: 'progress' });
      }
    }
    save();
    return none();
  }],
  ['post', /^\/todos\/([^/]+)\/reopen$/, ({ config, match, body }) => {
    const user = currentUser(config);
    const t = owned(user, match[1]);
    if (!t.completedOnUtc) throw new Fail(409, 'Not completed', 'Only completed todos can be reopened.');
    const due = resolveDue(body ?? {}, { required: false });
    assertSlot(user);
    t.completedOnUtc = null;
    t.dueOnUtc = due ?? (new Date(t.dueOnUtc) < new Date() ? iso(D) : t.dueOnUtc);
    save();
    return none();
  }],

  // pomodoro
  ['get', /^\/pomodoro\/current$/, ({ config }) => {
    const user = currentUser(config);
    settleSessions(user);
    const now = Date.now();
    const running = sessionsOf(user).find((s) => s.status === 'Running');
    const base = { sessionId: null, todoItemId: null, startedOnUtc: null, focusEndsOnUtc: null, breakEndsOnUtc: null, serverNowUtc: iso() };
    if (running) {
      return ok({ ...base, state: 'Focusing', sessionId: running.id, todoItemId: running.todoItemId, startedOnUtc: running.startedOnUtc, focusEndsOnUtc: new Date(focusEndOf(running)).toISOString() });
    }
    const breakEnd = lastBreakEnd(user);
    return ok(breakEnd > now ? { ...base, state: 'Break', breakEndsOnUtc: new Date(breakEnd).toISOString() } : { ...base, state: 'Idle' });
  }],
  ['post', /^\/pomodoro\/sessions$/, ({ config, body }) => {
    const user = currentUser(config);
    const minutes = body.focusMinutes ?? 25;
    required(minutes >= FOCUS.min && minutes <= FOCUS.max, 'focusMinutes', `Focus time must be between ${FOCUS.min} and ${FOCUS.max} minutes`);
    const todo = owned(user, body.todoItemId);
    if (todo.completedOnUtc) throw new Fail(409, 'PomodoroSession.TodoAlreadyCompleted', 'You cannot focus on a todo that is already completed');
    settleSessions(user);
    if (sessionsOf(user).some((s) => s.status === 'Running')) throw new Fail(409, 'PomodoroSession.AlreadyRunning', 'You already have a running pomodoro session. Finish or cancel it first');
    const left = lastBreakEnd(user) - Date.now();
    if (left > 0) throw new Fail(409, 'PomodoroSession.BreakInProgress', `Take a real break. You can start a new session in ${Math.ceil(left / 60000)} minute(s)`);
    const session = { id: uid(), userId: user.id, todoItemId: todo.id, startedOnUtc: iso(), focusMs: minutes * 60e3, status: 'Running', endedOnUtc: null, breakEndsOnUtc: null };
    getDb().sessions.push(session); save();
    return { status: 201, data: { id: session.id, startedOnUtc: session.startedOnUtc, focusEndsOnUtc: new Date(focusEndOf(session)).toISOString() } };
  }],
  ['get', /^\/pomodoro\/sessions$/, ({ config, params }) => {
    const user = currentUser(config);
    settleSessions(user);
    let list = sessionsOf(user).sort((a, b) => new Date(b.startedOnUtc) - new Date(a.startedOnUtc));
    if (params.todoItemId) list = list.filter((s) => s.todoItemId === params.todoItemId);
    const pageSize = Number(params.pageSize) || 10;
    const page = Math.max(1, Number(params.page) || 1);
    const items = list.slice((page - 1) * pageSize, page * pageSize).map((s) => ({
      id: s.id, todoItemId: s.todoItemId, todoTitle: getDb().todos.find((t) => t.id === s.todoItemId)?.title ?? null,
      status: s.status, startedOnUtc: s.startedOnUtc, endedOnUtc: s.endedOnUtc, plannedFocusMinutes: Math.round(s.focusMs / 60000),
    }));
    return ok({ items, page, pageSize, totalCount: list.length, hasNextPage: page * pageSize < list.length, hasPreviousPage: page > 1 });
  }],
  ['post', /^\/pomodoro\/sessions\/([^/]+)\/complete$/, ({ config, match }) => {
    const user = currentUser(config);
    settleSessions(user);
    const s = sessionOf(user, match[1]);
    if (s.status !== 'Running') throw new Fail(409, 'PomodoroSession.NotRunning', 'This pomodoro session is not running');
    if (Date.now() + FOCUS.toleranceMs < focusEndOf(s)) throw new Fail(409, 'PomodoroSession.FocusNotOverYet', 'The focus time is not over yet. Cancel the session if you want to stop early');
    s.status = 'Completed'; s.endedOnUtc = new Date(focusEndOf(s)).toISOString(); s.breakEndsOnUtc = new Date(focusEndOf(s) + FOCUS.breakMs).toISOString(); save();
    return none();
  }],
  ['post', /^\/pomodoro\/sessions\/([^/]+)\/cancel$/, ({ config, match }) => {
    const user = currentUser(config);
    settleSessions(user);
    const s = sessionOf(user, match[1]);
    if (s.status !== 'Running') throw new Fail(409, 'PomodoroSession.NotRunning', 'This pomodoro session is not running');
    s.status = 'Cancelled'; s.endedOnUtc = iso(); save();
    return none();
  }],

  // history (the points ledger). Seeded on first use, a few entries per day.
  ['get', /^\/progress\/history$/, ({ config, params }) => {
    const user = currentUser(config);
    const list = historyOf(user);
    const limit = Number(params.limit) || 20;
    const start = Number(params.cursor) || 0;
    return ok({ items: list.slice(start, start + limit), nextCursor: start + limit < list.length ? String(start + limit) : null });
  }],
  ['post', /^\/progress\/history\/clear$/, ({ config }) => {
    const user = currentUser(config);
    const count = historyOf(user).length;
    getDb().history = getDb().history.filter((e) => e.userId !== user.id); save();
    return ok({ clearedCount: count });
  }],
  ['post', /^\/progress\/history\/clear-by-day$/, ({ config, body }) => {
    const user = currentUser(config);
    const [from, to] = dayRange(body);
    const gone = historyOf(user).filter((e) => new Date(e.createdOnUtc) >= from && new Date(e.createdOnUtc) < to);
    getDb().history = getDb().history.filter((e) => !gone.includes(e)); save();
    return ok({ clearedCount: gone.length });
  }],
  ['post', /^\/progress\/history\/clear-selected$/, ({ config, body }) => {
    const user = currentUser(config);
    const ids = new Set(body.ids ?? []);
    const gone = historyOf(user).filter((e) => ids.has(e.id));
    getDb().history = getDb().history.filter((e) => !gone.includes(e)); save();
    return ok({ clearedCount: gone.length });
  }],
  // notifications
  ['get', /^\/notifications\/unread-count$/, ({ config }) => {
    const user = currentUser(config);
    return ok({ unreadNotificationsCount: getDb().notifications.filter((n) => n.userId === user.id && !n.isRead).length });
  }],
  ['get', /^\/notifications$/, ({ config, params }) => {
    const user = currentUser(config);
    let list = getDb().notifications.filter((n) => n.userId === user.id).sort((a, b) => new Date(b.createdOnUtc) - new Date(a.createdOnUtc));
    if (params.unreadOnly === true || params.unreadOnly === 'true') list = list.filter((n) => !n.isRead);
    const limit = Number(params.limit) || 20;
    const start = Number(params.cursor) || 0;
    const end = start + limit;
    return ok({ items: list.slice(start, end).map(toNotification), nextCursor: end < list.length ? String(end) : null });
  }],
  ['post', /^\/notifications\/clear$/, ({ config }) => {
    const user = currentUser(config);
    const mine = getDb().notifications.filter((n) => n.userId === user.id);
    getDb().notifications = getDb().notifications.filter((n) => n.userId !== user.id); save();
    return ok({ clearedCount: mine.length });
  }],
  ['post', /^\/notifications\/clear-selected$/, ({ config, body }) => {
    const user = currentUser(config);
    const ids = new Set(body.ids ?? []);
    const gone = getDb().notifications.filter((n) => n.userId === user.id && ids.has(n.id));
    getDb().notifications = getDb().notifications.filter((n) => !gone.includes(n)); save();
    return ok({ clearedCount: gone.length });
  }],
  ['post', /^\/notifications\/clear-by-day$/, ({ config, body }) => {
    const user = currentUser(config);
    const [from, to] = dayRange(body);
    const gone = getDb().notifications.filter((n) => n.userId === user.id && new Date(n.createdOnUtc) >= from && new Date(n.createdOnUtc) < to);
    getDb().notifications = getDb().notifications.filter((n) => !gone.includes(n)); save();
    return ok({ clearedCount: gone.length });
  }],
  ['delete', /^\/notifications\/([^/]+)$/, ({ config, match }) => {
    const user = currentUser(config);
    const n = getDb().notifications.find((x) => x.id === match[1] && x.userId === user.id);
    if (!n) throw new Fail(404, 'Notification not found', 'This notification does not exist.');
    getDb().notifications = getDb().notifications.filter((x) => x !== n); save();
    return none();
  }],
  ['post', /^\/notifications\/read-all$/, ({ config }) => {
    const user = currentUser(config);
    const unread = getDb().notifications.filter((n) => n.userId === user.id && !n.isRead);
    unread.forEach((n) => { n.isRead = true; }); save();
    return ok({ readCount: unread.length });
  }],
  ['post', /^\/notifications\/([^/]+)\/read$/, ({ config, match }) => {
    const user = currentUser(config);
    const n = getDb().notifications.find((x) => x.id === match[1] && x.userId === user.id);
    if (!n) throw new Fail(404, 'Notification not found', 'This notification does not exist.');
    n.isRead = true; save();
    return none();
  }],
];

// ---------- axios adapter ----------
const parseBody = (data) => {
  if (!data) return {};
  if (typeof data === 'string') { try { return JSON.parse(data); } catch { return {}; } }
  return data;
};

export default function mockAdapter(config) {
  return new Promise((resolve, reject) => {
    setTimeout(() => {
      try {
        const method = String(config.method ?? 'get').toLowerCase();
        const url = String(config.url ?? '').split('?')[0];
        const route = routes.find(([m, re]) => m === method && re.test(url));
        if (!route) throw new Fail(404, 'Not found', `The demo API has no ${method.toUpperCase()} ${url}.`);
        const result = route[2]({ config, body: parseBody(config.data), params: config.params ?? {}, match: route[1].exec(url) });
        resolve({ data: result.data, status: result.status, statusText: 'OK', headers: {}, config, request: {} });
      } catch (e) {
        const fail = e instanceof Fail ? e : new Fail(500, 'Demo API error', String(e?.message ?? e));
        if (!(e instanceof Fail)) console.error(e);
        reject(new AxiosError(fail.title, 'ERR_BAD_REQUEST', config, {}, { status: fail.status, statusText: '', headers: {}, config, data: fail.problem() }));
      }
    }, DELAY);
  });
}
