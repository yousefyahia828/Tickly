import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import { pomodoroApi, todosApi } from '../api';
import { notify } from '../notify';
import { asUtc } from '../utils';
import FocusDialog from '../Components/Pomodoro/FocusDialog';
import { formatClock, progressFor, remainingFor, serverNow } from '../Components/Pomodoro/clock';

const PomodoroContext = createContext(null);
export const usePomodoro = () => useContext(PomodoroContext);

const toMs = (s) => (s ? new Date(asUtc(s)).getTime() : null);

const IDLE = {
  state: 'Idle', sessionId: null, todoItemId: null,
  startedMs: null, focusEndsMs: null, breakEndsMs: null, offsetMs: 0,
};

// One running focus session per user, then a break during which the API refuses a new one.
// The server is the source of truth: this provider loads GET /pomodoro/current, counts down locally
// from the returned timestamps, and asks the API to complete the session when the time is up.
export function PomodoroProvider({ children }) {
  const [snap, setSnap] = useState(IDLE);
  const [nowMs, setNowMs] = useState(() => Date.now());
  const [titles, setTitles] = useState({}); // todo id -> title, for the bar
  const [dialogTodo, setDialogTodo] = useState(null);
  const snapRef = useRef(snap);
  const completing = useRef(false);
  const breakAnnounced = useRef(null);

  useEffect(() => { snapRef.current = snap; }, [snap]);

  // A plain promise chain (not async/await) so it is safe to call from an effect.
  const refresh = useCallback(() => pomodoroApi.current()
    .then((d) => {
      const next = {
        state: d.state,
        sessionId: d.sessionId,
        todoItemId: d.todoItemId,
        startedMs: toMs(d.startedOnUtc),
        focusEndsMs: toMs(d.focusEndsOnUtc),
        breakEndsMs: toMs(d.breakEndsOnUtc),
        offsetMs: toMs(d.serverNowUtc) - Date.now(),
      };
      setSnap(next);
      setNowMs(Date.now());
      return next;
    })
    .catch(() => null), // offline or signed out: keep what we have
  []);

  const finish = useCallback(async (s) => {
    completing.current = true;
    try {
      await pomodoroApi.complete(s.sessionId);
      const next = await refresh();
      const minutes = next?.breakEndsMs ? Math.max(1, Math.round((next.breakEndsMs - s.focusEndsMs) / 60000)) : 5;
      notify.success(`Focus session complete. Take a ${minutes} min break.`);
    } catch {
      // The job may have completed it first, or our clock was a little ahead. Resync; the next tick retries if needed.
      await refresh();
    } finally {
      completing.current = false;
    }
  }, [refresh]);

  useEffect(() => { refresh(); }, [refresh]);

  // Background tabs throttle timers, so resync as soon as the tab is looked at again.
  useEffect(() => {
    const onWake = () => { if (document.visibilityState === 'visible') refresh(); };
    document.addEventListener('visibilitychange', onWake);
    window.addEventListener('focus', onWake);
    return () => {
      document.removeEventListener('visibilitychange', onWake);
      window.removeEventListener('focus', onWake);
    };
  }, [refresh]);

  const active = snap.state !== 'Idle';
  useEffect(() => {
    if (!active) return undefined;
    const id = setInterval(() => {
      setNowMs(Date.now());
      const s = snapRef.current;
      const now = serverNow(s, Date.now());
      if (s.state === 'Focusing' && now >= s.focusEndsMs && !completing.current) {
        finish(s);
      } else if (s.state === 'Break' && now >= s.breakEndsMs && breakAnnounced.current !== s.breakEndsMs) {
        breakAnnounced.current = s.breakEndsMs;
        notify.info('Break is over. Ready for the next session?');
        refresh();
      }
    }, 1000);
    return () => clearInterval(id);
  }, [active, finish, refresh]);

  // Show the todo title in the bar. After a page reload we only know its id, so fetch it once.
  const todoId = snap.state === 'Focusing' ? snap.todoItemId : null;
  const knownTitle = todoId ? titles[todoId] : null;
  useEffect(() => {
    if (!todoId || knownTitle) return;
    todosApi.get(todoId)
      .then((t) => setTitles((all) => ({ ...all, [todoId]: t.title })))
      .catch(() => {});
  }, [todoId, knownTitle]);

  const remainingMs = remainingFor(snap, nowMs);
  const progress = progressFor(snap, nowMs);

  // Put the countdown in the tab title while a session or break is running.
  const tabLabel = active ? `${formatClock(remainingMs)} ${snap.state === 'Focusing' ? 'Focus' : 'Break'}` : null;
  useEffect(() => {
    if (!tabLabel) return undefined;
    const previous = document.title;
    document.title = `${tabLabel} · ${previous}`;
    return () => { document.title = previous; };
  }, [tabLabel]);

  const startFocus = useCallback(async (todo, minutes) => {
    try {
      await pomodoroApi.start(todo.id, minutes);
    } catch (e) {
      await refresh(); // e.g. a session or break we did not know about
      throw e;
    }
    setTitles((all) => ({ ...all, [todo.id]: todo.title }));
    await refresh();
  }, [refresh]);

  const cancel = useCallback(async () => {
    const s = snapRef.current;
    if (s.state !== 'Focusing') return;
    try {
      await pomodoroApi.cancel(s.sessionId);
      notify.info('Focus session cancelled');
    } catch (e) {
      notify.error(e);
    }
    await refresh();
  }, [refresh]);

  // Called from the todo rows. The API enforces the rules; these checks only save a pointless dialog.
  const requestFocus = useCallback((todo) => {
    const s = snapRef.current;
    const now = serverNow(s, Date.now());
    if (s.state === 'Focusing' && s.todoItemId === todo.id) return; // already focusing on this todo: nothing to start
    if (s.state === 'Focusing') {
      notify.info('You already have a focus session running. Finish or cancel it first.');
      return;
    }
    if (s.state === 'Break' && now < s.breakEndsMs) {
      notify.info(`Take a real break. You can start again in ${formatClock(s.breakEndsMs - now)}.`);
      return;
    }
    setDialogTodo(todo);
  }, []);

  const value = useMemo(() => ({
    state: snap.state,
    sessionId: snap.sessionId,
    focusedTodoId: todoId,
    title: knownTitle ?? '',
    remainingMs,
    progress,
    requestFocus,
    cancel,
  }), [snap.state, snap.sessionId, todoId, knownTitle, remainingMs, progress, requestFocus, cancel]);

  return (
    <PomodoroContext.Provider value={value}>
      {children}
      {dialogTodo && (
        <FocusDialog todo={dialogTodo} onClose={() => setDialogTodo(null)}
          onStart={async (minutes) => { await startFocus(dialogTodo, minutes); setDialogTodo(null); }} />
      )}
    </PomodoroContext.Provider>
  );
}
