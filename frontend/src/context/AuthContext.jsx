import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { AUTH_TOKEN_KEY, UNAUTHORIZED_EVENT } from '../api/client';
import { getCurrentUser, loginUser, registerUser } from '../api/authApi';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [token, setToken] = useState(() => localStorage.getItem(AUTH_TOKEN_KEY));
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(() => Boolean(localStorage.getItem(AUTH_TOKEN_KEY)));

  const clearSession = useCallback(() => {
    localStorage.removeItem(AUTH_TOKEN_KEY);
    setToken(null);
    setUser(null);
  }, []);

  const persistSession = useCallback((authPayload) => {
    localStorage.setItem(AUTH_TOKEN_KEY, authPayload.accessToken);
    setToken(authPayload.accessToken);
    setUser(authPayload.user);
  }, []);

  useEffect(() => {
    let active = true;

    if (!token || user) {
      return undefined;
    }

    getCurrentUser()
      .then((profile) => {
        if (active) {
          setUser(profile);
          setLoading(false);
        }
      })
      .catch(() => {
        if (active) {
          clearSession();
          setLoading(false);
        }
      });

    return () => {
      active = false;
    };
  }, [token, user, clearSession]);

  useEffect(() => {
    const handleUnauthorized = () => {
      clearSession();
      setLoading(false);
    };

    globalThis.addEventListener(UNAUTHORIZED_EVENT, handleUnauthorized);
    return () => {
      globalThis.removeEventListener(UNAUTHORIZED_EVENT, handleUnauthorized);
    };
  }, [clearSession]);

  const login = useCallback(
    async (credentials) => {
      const data = await loginUser(credentials);
      persistSession(data);
      return data.user;
    },
    [persistSession],
  );

  const register = useCallback(
    async (payload) => {
      const data = await registerUser(payload);
      persistSession(data);
      return data.user;
    },
    [persistSession],
  );

  const refreshUser = useCallback(async () => {
    const profile = await getCurrentUser();
    setUser(profile);
    return profile;
  }, []);

  const value = useMemo(
    () => ({
      user,
      token,
      loading,
      isAuthenticated: Boolean(token && user),
      isAdmin: user?.role === 'Admin',
      login,
      register,
      logout: clearSession,
      refreshUser,
    }),
    [user, token, loading, login, register, clearSession, refreshUser],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider.');
  }
  return context;
}
