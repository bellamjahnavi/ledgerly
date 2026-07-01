import { isAxiosError } from 'axios';
import type { ApiError } from '../types';

export function extractErrorMessage(error: unknown): string {
  if (isAxiosError<ApiError>(error)) {
    const data = error.response?.data;
    if (data?.errors) {
      return Object.values(data.errors).flat().join(' ');
    }
    if (data?.title) {
      return data.title;
    }
    return error.message;
  }
  return error instanceof Error ? error.message : 'Something went wrong.';
}
