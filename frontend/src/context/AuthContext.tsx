import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { useNavigate } from 'react-router-dom';
import { requestToken } from '../api/auth';
import {
  clearStoredToken,
  readStoredToken,
  setUnauthorizedHandler,
  writeStoredToken,
} from '../api/client';

export interface AuthContextValue {
  token: string | null;
  isAuthenticated: boolean;
  login: (username: string, password: string) => Promise<void>;
  logout: () => void;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  // Seeded from localStorage so a page refresh does not log the user out.
  const [token, setToken] = useState<string | null>(() => readStoredToken());
  const navigate = useNavigate();

  const logout = useCallback(() => {
    clearStoredToken();
    setToken(null);
    navigate('/login', { replace: true });
  }, [navigate]);

  // One place handles an expired or invalid token on any authenticated request.
  useEffect(() => {
    setUnauthorizedHandler(() => {
      setToken(null);
      navigate('/login', { replace: true });
    });

    return () => setUnauthorizedHandler(null);
  }, [navigate]);

  const login = useCallback(async (username: string, password: string) => {
    const issuedToken = await requestToken(username, password);
    writeStoredToken(issuedToken);
    setToken(issuedToken);
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({ token, isAuthenticated: token !== null, login, logout }),
    [token, login, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);

  if (context === null) {
    throw new Error('useAuth must be used inside an AuthProvider');
  }

  return context;
}
