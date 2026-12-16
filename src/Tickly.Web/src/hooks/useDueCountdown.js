import { useEffect, useState, useSyncExternalStore } from 'react';
import { getClockVersion, serverNow, subscribeServerClock } from '../serverClock';
import { asUtc } from '../utils';

const MINUTE = 60_000;
const MARGIN_MS = 50; // land just after the boundary, never just before it

// Time until the label produced by dueIn() changes next:
// - before the due time: whenever the time left crosses a whole minute, and at the due instant itself;
// - after it: whenever another whole minute has passed.
const msUntilLabelChanges = (due) => {
  const diff = due - serverNow();
  if (diff > 0) return diff % MINUTE || MINUTE;
  return MINUTE - ((-diff) % MINUTE);
};

// Re-renders the calling component exactly when its due label (and its overdue state) changes. One timer per
// open row instead of a shared clock on the wall-clock minute, so a todo flips to Overdue at its due time.
// The label itself is still computed from serverNow() by dueIn(); this hook only decides when to re-render.
export default function useDueCountdown(dueOnUtc, enabled = true) {
  const [, setTick] = useState(0);
  // A better estimate of the server clock moves every boundary: time the label again.
  const clockVersion = useSyncExternalStore(subscribeServerClock, getClockVersion);

  useEffect(() => {
    if (!dueOnUtc || !enabled) return undefined;
    const due = new Date(asUtc(dueOnUtc)).getTime();
    if (Number.isNaN(due)) return undefined;

    let timer;
    const schedule = () => {
      clearTimeout(timer);
      timer = setTimeout(() => { setTick((n) => n + 1); schedule(); }, msUntilLabelChanges(due) + MARGIN_MS);
    };
    // Background tabs throttle timers, so catch up as soon as the tab is looked at again.
    const onWake = () => {
      if (document.visibilityState === 'visible') { setTick((n) => n + 1); schedule(); }
    };

    schedule();
    document.addEventListener('visibilitychange', onWake);
    window.addEventListener('focus', onWake);
    return () => {
      clearTimeout(timer);
      document.removeEventListener('visibilitychange', onWake);
      window.removeEventListener('focus', onWake);
    };
  }, [dueOnUtc, enabled, clockVersion]);
}