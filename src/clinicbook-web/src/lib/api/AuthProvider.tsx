import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';

import { authApi, type LoginRequest, type RegisterRequest } from './api';
import { AuthContext, type AuthContextValue, type AuthStatus } from './authContext';
import type { AuthUser } from './types';

interface AuthProviderProps {
  children: ReactNode;
}

export function AuthProvider({ children }: AuthProviderProps) {
  const [user, setUserState] = useState<AuthUser | null>(null);
  const [status, setStatus] = useState<AuthStatus>('loading');

  const setUser = useCallback((nextUser: AuthUser | null) => {
    setUserState(nextUser);
    setStatus(nextUser ? 'authenticated' : 'unauthenticated');
  }, []);

  useEffect(() => {
    let active = true;
    authApi
      .getMe()
      .then((currentUser) => {
        if (active) {
          setUser(currentUser);
        }
      })
      .catch(() => {
        if (active) {
          setUser(null);
        }
      });
    return () => {
      active = false;
    };
  }, [setUser]);

  useEffect(() => {
    const handleUnauthenticated = () => setUser(null);
    window.addEventListener('clinicbook:unauthenticated', handleUnauthenticated);
    return () => window.removeEventListener('clinicbook:unauthenticated', handleUnauthenticated);
  }, [setUser]);

  const login = useCallback(
    async (email: string, password: string, twoFactorCode?: string, recoveryCode?: string) => {
      const request: LoginRequest = { email, password };
      if (twoFactorCode) {
        request.twoFactorCode = twoFactorCode;
      }
      if (recoveryCode) {
        request.recoveryCode = recoveryCode;
      }
      const result = await authApi.login(request);
      if (result.user) {
        setUser(result.user);
      }
      return result;
    },
    [setUser]
  );

  const register = useCallback(async (input: RegisterRequest) => {
    const result = await authApi.register(input);
    return result;
  }, []);

  const logout = useCallback(async () => {
    try {
      await authApi.logout();
    } finally {
      setUser(null);
    }
  }, [setUser]);

  const refresh = useCallback(async () => {
    const result = await authApi.refresh();
    setUser(result.user ?? null);
  }, [setUser]);

  const hasRole = useCallback(
    (...roles: string[]) => Boolean(user?.roles.some((role) => roles.includes(role))),
    [user]
  );

  const value = useMemo<AuthContextValue>(
    () => ({ user, status, login, register, logout, refresh, setUser, hasRole }),
    [user, status, login, register, logout, refresh, setUser, hasRole]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
