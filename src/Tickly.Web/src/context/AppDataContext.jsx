import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { notificationsApi, progressApi } from '../api';

const AppDataContext = createContext(null);
export const useAppData = () => useContext(AppDataContext);

// Shared live numbers (progress + unread count) shown in the header and refreshed after changes.
export function AppDataProvider({ children }) {
  const [progress, setProgress] = useState(null);
  const [unread, setUnread] = useState(0);

  const refreshProgress = useCallback(
    () => progressApi.get().then(setProgress).catch(() => {}), []);
  const refreshUnread = useCallback(
    () => notificationsApi.unreadCount().then((r) => setUnread(r.unreadNotificationsCount)).catch(() => {}), []);

  useEffect(() => {
    refreshProgress();
    refreshUnread();
    const timer = window.setInterval(refreshUnread, 60000);
    return () => window.clearInterval(timer);
  }, [refreshProgress, refreshUnread]);

  const value = useMemo(
    () => ({ progress, unread, refreshProgress, refreshUnread }),
    [progress, unread, refreshProgress, refreshUnread],
  );
  return <AppDataContext.Provider value={value}>{children}</AppDataContext.Provider>;
}
