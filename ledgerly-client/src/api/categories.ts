import { apiClient } from './client';
import type { Category } from '../types';

export function getCategories() {
  return apiClient.get<Category[]>('/categories').then((res) => res.data);
}

export function createCategory(name: string) {
  return apiClient.post<Category>('/categories', { name }).then((res) => res.data);
}

export function updateCategory(id: number, name: string) {
  return apiClient.put<Category>(`/categories/${id}`, { name }).then((res) => res.data);
}

export function deleteCategory(id: number) {
  return apiClient.delete(`/categories/${id}`);
}
