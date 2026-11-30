import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { toast } from 'react-toastify';
import { authApi, usersApi } from '../api';
import { refreshAccessToken, setSessionExpiredHandler, tokenStore } from '../api/client';

const AuthContext = createContext(null);
export const useAuth = () => useContext(AuthContext);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);
  const [ready, setReady] = useState(false);

  const loadUser = useCallback(async () => {
    const me = await usersApi.me();
    setUser(me);
    return me;
  }, []);

  // On page load the in-memory token is gone, so try the refresh cookie first.
  useEffect(() => {
    setSessionExpiredHandler(() => {
      setUser(null);
      toast.warning('Your session expired. Sign in again.', { toastId: 'session-expired' });
    });
    (async () => {
      try {
        await refreshAccessToken();
        await loadUser();
      } catch {
        tokenStore.clear();
      } finally {
        setReady(true);
      }
    })();
  }, [loadUser]);

  const login = useCallback(async (email, password) => {
    const { accessToken } = await authApi.login(email, password);
    tokenStore.set(accessToken);
    return loadUser();
  }, [loadUser]);

  // Register returns only the new user id, so sign in right after.
  const register = useCallback(async (form) => {
    await authApi.register(form);
    return login(form.email, form.password);
  }, [login]);

  // Tells the API to drop the refresh cookie, then clears the local session either way.
  const logout = useCallback(async () => {
    try { await authApi.logout(); } catch { /* clear locally anyway */ }
    tokenStore.clear();
    setUser(null);
    toast.info('You are signed out');
  }, []);

  // Deletes the account for good (the API cascades every related row), then drops the local session.
  // The delete endpoint does not clear the refresh cookie, so call logout to get rid of it.
  const deleteAccount = useCallback(async (password) => {
    await usersApi.deleteAccount(password);
    try { await authApi.logout(); } catch { /* the refresh token is already gone with the account */ }
    tokenStore.clear();
    setUser(null);
    toast.success('Your account has been deleted.');
  }, []);

  const value = useMemo(
    () => ({ user, ready, login, register, logout, deleteAccount, refreshUser: loadUser }),
    [user, ready, login, register, logout, deleteAccount, loadUser],
  );
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
