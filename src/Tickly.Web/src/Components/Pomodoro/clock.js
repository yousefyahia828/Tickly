// Time helpers for the focus timer. The server owns the clock: every timestamp comes from the API,
// and `offsetMs` (server now minus browser now, measured when the state was loaded) corrects clock drift.

export const formatClock = (ms) => {
  const total = Math.max(0, Math.ceil(ms / 1000));
  const m = Math.floor(total / 60);
  const s = total % 60;
  return `${m}:${String(s).padStart(2, '0')}`;
};

export const serverNow = (snap, browserNowMs) => browserNowMs + snap.offsetMs;

export const remainingFor = (snap, browserNowMs) => {
  const now = serverNow(snap, browserNowMs);
  if (snap.state === 'Focusing') return Math.max(0, snap.focusEndsMs - now);
  if (snap.state === 'Break') return Math.max(0, snap.breakEndsMs - now);
  return 0;
};

export const progressFor = (snap, browserNowMs) => {
  if (snap.state !== 'Focusing') return 0;
  const total = snap.focusEndsMs - snap.startedMs;
  if (total <= 0) return 1;
  return Math.min(1, Math.max(0, (serverNow(snap, browserNowMs) - snap.startedMs) / total));
};
