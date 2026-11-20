import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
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
    setSessionExpiredHandler(() => setUser(null));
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

  // The API has no logout endpoint: this clears the local session only.
  const logout = useCallback(() => {
    tokenStore.clear();
    setUser(null);
  }, []);

  const value = useMemo(
    () => ({ user, ready, login, register, logout, refreshUser: loadUser }),
    [user, ready, login, register, logout, loadUser],
  );
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
