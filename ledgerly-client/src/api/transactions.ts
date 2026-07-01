import { apiClient } from './client';
import type { ImportResult, PagedResult, Transaction, TransactionInput, TransactionQuery } from '../types';

export function getTransactions(query: TransactionQuery) {
  return apiClient
    .get<PagedResult<Transaction>>('/transactions', { params: query })
    .then((res) => res.data);
}

export function createTransaction(input: TransactionInput) {
  return apiClient.post<Transaction>('/transactions', input).then((res) => res.data);
}

export function updateTransaction(id: number, input: TransactionInput) {
  return apiClient.put<Transaction>(`/transactions/${id}`, input).then((res) => res.data);
}

export function deleteTransaction(id: number) {
  return apiClient.delete(`/transactions/${id}`);
}

export function importTransactions(file: File, year: number, paymentMethod: string) {
  const formData = new FormData();
  formData.append('file', file);
  formData.append('year', String(year));
  formData.append('paymentMethod', paymentMethod);
  return apiClient.post<ImportResult>('/transactions/import', formData).then((res) => res.data);
}
