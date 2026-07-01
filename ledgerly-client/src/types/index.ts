export const TransactionType = {
  Income: 0,
  Expense: 1,
} as const;

export type TransactionType = (typeof TransactionType)[keyof typeof TransactionType];

export interface Category {
  id: number;
  name: string;
  isDefault: boolean;
}

export interface Transaction {
  id: number;
  date: string;
  amount: number;
  type: TransactionType;
  description?: string | null;
  paymentMethod: string;
  categoryId: number;
  categoryName: string;
  runningBalance: number;
  createdAt: string;
  updatedAt: string;
}

export interface TransactionInput {
  date: string;
  amount: number;
  type: TransactionType;
  description?: string;
  paymentMethod: string;
  categoryId: number;
}

export interface TransactionQuery {
  startDate?: string;
  endDate?: string;
  categoryId?: number;
  type?: TransactionType;
  page: number;
  pageSize: number;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface CategoryBreakdownItem {
  categoryId: number;
  categoryName: string;
  type: TransactionType;
  total: number;
}

export interface DashboardSummary {
  runningBalance: number;
  monthlyIncome: number;
  monthlyExpense: number;
  year: number;
  month: number;
  categoryBreakdown: CategoryBreakdownItem[];
}

export interface AuthResponse {
  token: string;
  expiresAtUtc: string;
  userId: string;
  email: string;
}

export interface ApiError {
  title: string;
  status: number;
  errors?: Record<string, string[]>;
}

export interface ImportSkippedRow {
  rowNumber: number;
  rawSummary: string;
  reason: string;
}

export interface ImportResult {
  importedCount: number;
  skippedCount: number;
  skippedRows: ImportSkippedRow[];
  totalDebits: number;
  totalCredits: number;
  netChange: number;
}
