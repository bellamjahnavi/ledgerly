import { apiClient } from './client';
import type { AuthResponse } from '../types';

export function register(email: string, password: string, confirmPassword: string) {
  return apiClient
    .post<AuthResponse>('/auth/register', { email, password, confirmPassword })
    .then((res) => res.data);
}

export function login(email: string, password: string) {
  return apiClient.post<AuthResponse>('/auth/login', { email, password }).then((res) => res.data);
}
