import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import { authApi } from '../../api/auth';
import { loadAuthToken, setAuthToken } from '../../api/client';
import type { RegisterCompanyPayload, User } from '../../api/types';

interface AuthContextValue {
  user: User | null;
  checking: boolean;
  login: (identifier: string, password: string) => Promise<void>;
  registerCompany: (payload: RegisterCompanyPayload) => Promise<string>;
  refreshUser: () => Promise<void>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [checking, setChecking] = useState(true);

  useEffect(() => {
    let alive = true;

    (async () => {
      try {
        const stored = await loadAuthToken();
        if (!stored) return;

        const me = await authApi.me();
        if (alive) setUser(me);
      } catch {
        await setAuthToken(null);
      } finally {
        if (alive) setChecking(false);
      }
    })();

    return () => {
      alive = false;
    };
  }, []);

  const login = useCallback(async (identifier: string, password: string) => {
    const result = await authApi.login(identifier, password);
    await setAuthToken(result.accessToken);
    setUser(result.user);
  }, []);

  const registerCompany = useCallback(async (payload: RegisterCompanyPayload) => {
    const result = await authApi.registerCompany(payload);
    return result.message;
  }, []);

  const refreshUser = useCallback(async () => {
    const me = await authApi.me();
    setUser(me);
  }, []);

  const logout = useCallback(async () => {
    await setAuthToken(null);
    setUser(null);
  }, []);

  const value = useMemo(
    () => ({ user, checking, login, registerCompany, refreshUser, logout }),
    [user, checking, login, registerCompany, refreshUser, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth phải nằm trong AuthProvider');
  return context;
}
