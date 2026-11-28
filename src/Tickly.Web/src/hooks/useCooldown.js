import { useCallback, useEffect, useState } from 'react';

// Front-end only cooldown for buttons that make the server send an email.
// The moment the cooldown ends is kept in localStorage, so a page refresh (or another tab) does not reset it.
//   const cd = useCooldown('verify-email:me@x.com', 60);
//   <button disabled={cd.active} onClick={async () => { await send(); cd.start(); }}>
//     {cd.active ? `Resend in ${cd.left}s` : 'Send'}
//   </button>
const PREFIX = 'tickly:cooldown:';

// For emails the server sends on its own (the verification email right after sign-up).
export function startCooldown(key, seconds) {
  try { localStorage.setItem(PREFIX + key, String(Date.now() + seconds * 1000)); } catch { /* ignore */ }
}

const secondsLeft = (until) => Math.max(0, Math.ceil((until - Date.now()) / 1000));

export default function useCooldown(key, seconds) {
  // A stored value further away than one full cooldown (e.g. the clock was changed) is ignored.
  const read = useCallback(() => {
    try {
      const until = Number(localStorage.getItem(PREFIX + key));
      return Number.isFinite(until) && until - Date.now() <= seconds * 1000 ? until : 0;
    } catch { return 0; }
  }, [key, seconds]);

  const [until, setUntil] = useState(read);
  const [left, setLeft] = useState(() => secondsLeft(read()));

  // The key changes when another account signs in on the same browser.
  useEffect(() => { setUntil(read()); }, [read]);

  useEffect(() => {
    setLeft(secondsLeft(until));
    if (secondsLeft(until) === 0) return undefined;
    const id = setInterval(() => {
      const s = secondsLeft(until);
      setLeft(s);
      if (s === 0) clearInterval(id);
    }, 1000);
    return () => clearInterval(id);
  }, [until]);

  // Starting the cooldown in one tab starts it in the others too.
  useEffect(() => {
    const onStorage = (e) => { if (e.key === PREFIX + key) setUntil(read()); };
    window.addEventListener('storage', onStorage);
    return () => window.removeEventListener('storage', onStorage);
  }, [key, read]);

  const start = useCallback(() => {
    startCooldown(key, seconds);
    setUntil(Date.now() + seconds * 1000);
  }, [key, seconds]);

  return { left, active: left > 0, start };
}
