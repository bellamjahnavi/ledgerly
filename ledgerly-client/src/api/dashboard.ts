import { apiClient } from './client';
import type { DashboardSummary } from '../types';

export function getDashboardSummary(year?: number, month?: number) {
  return apiClient
    .get<DashboardSummary>('/dashboard/summary', { params: { year, month } })
    .then((res) => res.data);
}
