import { useSyncExternalStore } from 'react';
import { serverNow, subscribeServerClock } from '../serverClock';

// One shared clock for everything that shows a relative time ("in 6m", "overdue by 1h 20m").
// A single timer wakes up right after every minute change and re-renders the components that call
// useNow(), instead of one timer per row. The labels themselves are always computed from serverNow()
// at render time, so the ticker only decides *when* to re-render, never what the text says.
let now = serverNow();
const listeners = new Set();
let timer = null;
let offClock = null;

const emit = () => {
  now = serverNow();
  listeners.forEach((listener) => listener());
};

const schedule = () => {
  clearTimeout(timer);
  timer = setTimeout(() => { emit(); schedule(); }, 60000 - (serverNow() % 60000) + 50);
};

// Background tabs throttle timers, so catch up as soon as the tab is looked at again.
const onWake = () => {
  if (document.visibilityState === 'visible') { emit(); schedule(); }
};

const subscribe = (listener) => {
  if (listeners.size === 0) {
    now = serverNow();
    schedule();
    // A better estimate of the server clock changes what the labels say: re-render right away.
    offClock = subscribeServerClock(() => { emit(); schedule(); });
    document.addEventListener('visibilitychange', onWake);
    window.addEventListener('focus', onWake);
  }
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
    if (listeners.size === 0) {
      clearTimeout(timer);
      if (offClock) { offClock(); offClock = null; }
      document.removeEventListener('visibilitychange', onWake);
      window.removeEventListener('focus', onWake);
    }
  };
};

export default function useNow() {
  return useSyncExternalStore(subscribe, () => now);
}
