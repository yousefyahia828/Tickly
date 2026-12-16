// The server decides when a todo is due and when its notification goes out, so every "time left" label is worked
// out from the server's clock instead of the device clock (a device that is a few minutes off made the labels and the
// notifications disagree). The API stamps each response with X-Server-Time (Unix ms); every response is one
// measurement of "server time minus device time". The measurement with the shortest round trip is the most
// accurate (its error is at most half the round trip), so the best one from the last few minutes is used.
export const SERVER_TIME_HEADER = 'x-server-time';

const WINDOW_MS = 10 * 60 * 1000; // how long a measurement stays usable
const MIN_CHANGE_MS = 250; // smaller corrections are ignored, so labels do not flicker

let offset = 0; // server time minus device time, in ms
let version = 0;
let samples = [];
const listeners = new Set();

export const serverNow = () => Date.now() + offset;
export const getClockVersion = () => version;
export const subscribeServerClock = (listener) => {
  listeners.add(listener);
  return () => listeners.delete(listener);
};

// sentAt / receivedAt are performance.now() values. That clock does not follow the device clock, so a device
// clock changed in the middle of a session is noticed (the old measurements are dropped).
export function recordServerTime(serverMs, sentAt, receivedAt) {
  if (!Number.isFinite(serverMs) || serverMs <= 0) return;
  const base = Date.now() - performance.now(); // device time at performance.now() === 0
  const rtt = Math.max(0, receivedAt - sentAt);
  samples = samples.filter((s) => receivedAt - s.receivedAt < WINDOW_MS && Math.abs(s.base - base) < 1000);
  samples.push({ receivedAt, rtt, base, offset: serverMs - (base + sentAt + rtt / 2) });
  const best = samples.reduce((a, b) => (b.rtt < a.rtt ? b : a));
  if (Math.abs(best.offset - offset) < MIN_CHANGE_MS) return;
  offset = best.offset;
  version += 1;
  listeners.forEach((listener) => listener());
}

// Called with every axios response (the request interceptor stamps config._sentAt). Responses without the header,
// like the ones from the in-browser mock API, are ignored and the device clock is used as is.
export function noteResponse(res) {
  const sentAt = res?.config?._sentAt;
  const value = res?.headers?.[SERVER_TIME_HEADER];
  if (sentAt == null || value == null) return;
  recordServerTime(Number(value), sentAt, performance.now());
}
