import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import {
  AUTH_TOKEN_KEY,
  UNAUTHORIZED_EVENT,
  bindClientSession,
  extractApiError,
} from '../api/client';
import { getCurrentUser, loginUser, registerUser } from '../api/authApi';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [token, setToken] = useState(() => localStorage.getItem(AUTH_TOKEN_KEY));
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(() => Boolean(localStorage.getItem(AUTH_TOKEN_KEY)));
  const [sessionError, setSessionError] = useState('');
  const [retryCounter, setRetryCounter] = useState(0);

  const sessionGenRef = useRef(0);

  const clearSession = useCallback(() => {
    sessionGenRef.current += 1;
    bindClientSession(null);
    localStorage.removeItem(AUTH_TOKEN_KEY);
    setToken(null);
    setUser(null);
    setSessionError('');
    setLoading(false);
  }, []);

  const persistSession = useCallback((authPayload) => {
    sessionGenRef.current += 1;
    bindClientSession(authPayload.accessToken);
    localStorage.setItem(AUTH_TOKEN_KEY, authPayload.accessToken);
    setToken(authPayload.accessToken);
    setUser(authPayload.user);
    setSessionError('');
    setLoading(false);
  }, []);

  useEffect(() => {
    let active = true;

    if (!token || user) {
      return undefined;
    }

    const requestGen = sessionGenRef.current;

    getCurrentUser()
      .then((profile) => {
        if (active && requestGen === sessionGenRef.current) {
          setUser(profile);
          setSessionError('');
          setLoading(false);
        }
      })
      .catch((err) => {
        if (!active || requestGen !== sessionGenRef.current) {
          return;
        }

        const status = err?.response?.status;
        if (status === 401 || status === 403) {
          clearSession();
        } else {
          setSessionError(
            extractApiError(err, 'Unable to verify your session. Check your connection and retry.'),
          );
          setLoading(false);
        }
      });

    return () => {
      active = false;
    };
  }, [token, user, retryCounter, clearSession]);

  useEffect(() => {
    const handleUnauthorized = () => {
      clearSession();
    };

    const handleStorageChange = (event) => {
      if (event.key !== AUTH_TOKEN_KEY) {
        return;
      }

      sessionGenRef.current += 1;
      const nextToken = event.newValue || null;
      bindClientSession(nextToken);
      setToken(nextToken);
      setUser(null);
      setSessionError('');
      setLoading(Boolean(nextToken));
    };

    globalThis.addEventListener(UNAUTHORIZED_EVENT, handleUnauthorized);
    globalThis.addEventListener('storage', handleStorageChange);

    return () => {
      globalThis.removeEventListener(UNAUTHORIZED_EVENT, handleUnauthorized);
      globalThis.removeEventListener('storage', handleStorageChange);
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
    const requestGen = sessionGenRef.current;
    const profile = await getCurrentUser();
    if (requestGen === sessionGenRef.current) {
      setUser(profile);
    }
    return profile;
  }, []);

  const syncCurrentUser = useCallback((updatedUser) => {
    if (!updatedUser) {
      return;
    }
    setUser((prev) => (prev && prev.id === updatedUser.id ? updatedUser : prev));
  }, []);

  const retrySession = useCallback(() => {
    if (!token) {
      return;
    }
    setSessionError('');
    setLoading(true);
    setRetryCounter((prev) => prev + 1);
  }, [token]);

  const value = useMemo(
    () => ({
      user,
      token,
      loading,
      sessionError,
      isAuthenticated: Boolean(token && user),
      isAdmin: user?.role === 'Admin',
      login,
      register,
      logout: clearSession,
      refreshUser,
      syncCurrentUser,
      retrySession,
    }),
    [
      user,
      token,
      loading,
      sessionError,
      login,
      register,
      clearSession,
      refreshUser,
      syncCurrentUser,
      retrySession,
    ],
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
