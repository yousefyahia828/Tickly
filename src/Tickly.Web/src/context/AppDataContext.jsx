import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import { notificationsApi, progressApi } from '../api';

const AppDataContext = createContext(null);
export const useAppData = () => useContext(AppDataContext);

// Shared live numbers (progress, unread count) plus two helpers for real-time updates:
// - version: bumps when the server pushes something, pages reload their data on change
// - subscribeNotifications: lets the notifications page receive pushed items
export function AppDataProvider({ children }) {
  const [progress, setProgress] = useState(null);
  const [unread, setUnread] = useState(0);
  const [version, setVersion] = useState(0);
  const [lastDelta, setLastDelta] = useState(null);
  const listeners = useRef(new Set());
  const changeListeners = useRef(new Set());

  const refreshProgress = useCallback(
    () => progressApi.get().then(setProgress).catch(() => {}), []);
  const refreshUnread = useCallback(
    () => notificationsApi.unreadCount().then((r) => setUnread(r.unreadNotificationsCount)).catch(() => {}), []);
  // progress.changed from SignalR: points and level are the truth, difference is for display only.
  // The payload lacks next level and slot limits, so we also refetch the full progress.
  const applyProgress = useCallback(({ points, level, difference }) => {
    setProgress((p) => (p ? { ...p, points, level } : p));
    if (difference) setLastDelta({ id: Date.now(), value: difference });
    progressApi.get().then(setProgress).catch(() => {});
  }, []);
  const bump = useCallback(() => setVersion((v) => v + 1), []);

  const subscribeNotifications = useCallback((fn) => {
    listeners.current.add(fn);
    return () => listeners.current.delete(fn);
  }, []);
  const addNotification = useCallback((n) => {
    setUnread((u) => u + 1);
    listeners.current.forEach((fn) => fn(n));
  }, []);

  // Read / dismiss / clear done in one notification list (the bell or the page) is announced here so the other
  // list updates too. Each change is { type: 'read' | 'remove', ids } | { type: 'readAll' } | { type: 'clear' }.
  const subscribeNotificationChanges = useCallback((fn) => {
    changeListeners.current.add(fn);
    return () => changeListeners.current.delete(fn);
  }, []);
  const announceNotificationChange = useCallback((change) => {
    changeListeners.current.forEach((fn) => fn(change));
  }, []);

  useEffect(() => {
    refreshProgress();
    refreshUnread();
    // Safety net only: live updates come from SignalR.
    const timer = window.setInterval(refreshUnread, 120000);
    return () => window.clearInterval(timer);
  }, [refreshProgress, refreshUnread]);

  const value = useMemo(
    () => ({ progress, unread, version, lastDelta, bump, applyProgress, refreshProgress, refreshUnread, subscribeNotifications, addNotification, subscribeNotificationChanges, announceNotificationChange }),
    [progress, unread, version, lastDelta, bump, applyProgress, refreshProgress, refreshUnread, subscribeNotifications, addNotification, subscribeNotificationChanges, announceNotificationChange],
  );
  return <AppDataContext.Provider value={value}>{children}</AppDataContext.Provider>;
}
