import React, { createContext, useContext, useState } from 'react';
import { apiClient } from '../api/client';
import { ApiResponse, AuthResponse, Role, UserProfile } from '../types';

interface AuthContextValue {
  user: UserProfile | null;
  isAuthenticated: boolean;
  hasRole: (roles: Role[]) => boolean;
  login: (email: string, password: string) => Promise<UserProfile>;
  register: (payload: {
    fullName: string;
    email: string;
    password: string;
    department?: string;
    phoneNumber?: string;
  }) => Promise<UserProfile>;
  refreshProfile: () => Promise<void>;
  logout: () => void;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

function loadStoredUser(): UserProfile | null {
  try {
    const raw = localStorage.getItem('samaroh_user');
    return raw ? (JSON.parse(raw) as UserProfile) : null;
  } catch {
    return null;
  }
}

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<UserProfile | null>(loadStoredUser);

  const persistAuth = (auth: AuthResponse) => {
    localStorage.setItem('samaroh_access_token', auth.accessToken);
    localStorage.setItem('samaroh_refresh_token', auth.refreshToken);
    localStorage.setItem('samaroh_user', JSON.stringify(auth.user));
    setUser(auth.user);
  };

  const login = async (email: string, password: string) => {
    const res = await apiClient.post<ApiResponse<AuthResponse>>('/auth/login', { email, password });
    persistAuth(res.data.data);
    return res.data.data.user;
  };

  const register = async (payload: {
    fullName: string;
    email: string;
    password: string;
    department?: string;
    phoneNumber?: string;
  }) => {
    const res = await apiClient.post<ApiResponse<AuthResponse>>('/auth/register', payload);
    persistAuth(res.data.data);
    return res.data.data.user;
  };

  const refreshProfile = async () => {
    const res = await apiClient.get<ApiResponse<UserProfile>>('/auth/profile');
    localStorage.setItem('samaroh_user', JSON.stringify(res.data.data));
    setUser(res.data.data);
  };

  const logout = () => {
    localStorage.removeItem('samaroh_access_token');
    localStorage.removeItem('samaroh_refresh_token');
    localStorage.removeItem('samaroh_user');
    setUser(null);
  };

  const hasRole = (roles: Role[]) =>
    Boolean(user?.roles.some((r) => roles.includes(r)));

  return (
    <AuthContext.Provider
      value={{
        user,
        isAuthenticated: Boolean(user && localStorage.getItem('samaroh_access_token')),
        hasRole,
        login,
        register,
        refreshProfile,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
