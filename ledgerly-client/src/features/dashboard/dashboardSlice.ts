import { createAsyncThunk, createSlice } from '@reduxjs/toolkit';
import * as dashboardApi from '../../api/dashboard';
import { extractErrorMessage } from '../../api/errors';
import type { DashboardSummary } from '../../types';

interface DashboardState {
  summary: DashboardSummary | null;
  status: 'idle' | 'loading' | 'error';
  error: string | null;
}

const initialState: DashboardState = {
  summary: null,
  status: 'idle',
  error: null,
};

export const fetchDashboardSummary = createAsyncThunk(
  'dashboard/fetchSummary',
  async (payload: { year?: number; month?: number } | undefined, { rejectWithValue }) => {
    try {
      return await dashboardApi.getDashboardSummary(payload?.year, payload?.month);
    } catch (err) {
      return rejectWithValue(extractErrorMessage(err));
    }
  },
);

const dashboardSlice = createSlice({
  name: 'dashboard',
  initialState,
  reducers: {},
  extraReducers: (builder) => {
    builder
      .addCase(fetchDashboardSummary.pending, (state) => {
        state.status = 'loading';
        state.error = null;
      })
      .addCase(fetchDashboardSummary.fulfilled, (state, action) => {
        state.status = 'idle';
        state.summary = action.payload;
      })
      .addCase(fetchDashboardSummary.rejected, (state, action) => {
        state.status = 'error';
        state.error = (action.payload as string) ?? 'Failed to load dashboard summary.';
      });
  },
});

export default dashboardSlice.reducer;
