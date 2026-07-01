import { createAsyncThunk, createSlice, type PayloadAction } from '@reduxjs/toolkit';
import * as transactionsApi from '../../api/transactions';
import { extractErrorMessage } from '../../api/errors';
import type { PagedResult, Transaction, TransactionInput, TransactionQuery } from '../../types';

interface TransactionsState {
  page: PagedResult<Transaction> | null;
  filters: TransactionQuery;
  status: 'idle' | 'loading' | 'error';
  error: string | null;
}

const initialState: TransactionsState = {
  page: null,
  filters: { page: 1, pageSize: 10 },
  status: 'idle',
  error: null,
};

export const fetchTransactions = createAsyncThunk(
  'transactions/fetchAll',
  async (query: TransactionQuery, { rejectWithValue }) => {
    try {
      return await transactionsApi.getTransactions(query);
    } catch (err) {
      return rejectWithValue(extractErrorMessage(err));
    }
  },
);

export const addTransaction = createAsyncThunk(
  'transactions/add',
  async (input: TransactionInput, { rejectWithValue }) => {
    try {
      return await transactionsApi.createTransaction(input);
    } catch (err) {
      return rejectWithValue(extractErrorMessage(err));
    }
  },
);

export const editTransaction = createAsyncThunk(
  'transactions/edit',
  async (payload: { id: number; input: TransactionInput }, { rejectWithValue }) => {
    try {
      return await transactionsApi.updateTransaction(payload.id, payload.input);
    } catch (err) {
      return rejectWithValue(extractErrorMessage(err));
    }
  },
);

export const removeTransaction = createAsyncThunk(
  'transactions/remove',
  async (id: number, { rejectWithValue }) => {
    try {
      await transactionsApi.deleteTransaction(id);
      return id;
    } catch (err) {
      return rejectWithValue(extractErrorMessage(err));
    }
  },
);

export const importTransactionsFile = createAsyncThunk(
  'transactions/importFile',
  async (payload: { file: File; year: number; paymentMethod: string }, { rejectWithValue }) => {
    try {
      return await transactionsApi.importTransactions(payload.file, payload.year, payload.paymentMethod);
    } catch (err) {
      return rejectWithValue(extractErrorMessage(err));
    }
  },
);

const transactionsSlice = createSlice({
  name: 'transactions',
  initialState,
  reducers: {
    setFilters(state, action: PayloadAction<Partial<TransactionQuery>>) {
      state.filters = { ...state.filters, ...action.payload };
    },
  },
  extraReducers: (builder) => {
    builder
      .addCase(fetchTransactions.pending, (state) => {
        state.status = 'loading';
        state.error = null;
      })
      .addCase(fetchTransactions.fulfilled, (state, action) => {
        state.status = 'idle';
        state.page = action.payload;
      })
      .addCase(fetchTransactions.rejected, (state, action) => {
        state.status = 'error';
        state.error = (action.payload as string) ?? 'Failed to load transactions.';
      })
      .addMatcher(
        (action) =>
          [addTransaction.rejected.type, editTransaction.rejected.type, removeTransaction.rejected.type].includes(
            action.type,
          ),
        (state, action: { payload?: string }) => {
          state.error = action.payload ?? 'Transaction operation failed.';
        },
      );
  },
});

export const { setFilters } = transactionsSlice.actions;
export default transactionsSlice.reducer;
