import { api } from './client';
import type { AuthResponse, RegisterCompanyPayload, User } from './types';

export const authApi = {
  login: (identifier: string, password: string) =>
    api.post<AuthResponse>('/api/auth/login', { identifier, password }),

  registerCompany: (payload: RegisterCompanyPayload) =>
    api.post<{ companyId: string; message: string }>('/api/auth/register-company', payload),

  me: () => api.get<User>('/api/me'),
};
