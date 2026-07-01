import { createAsyncThunk, createSlice } from '@reduxjs/toolkit';
import * as authApi from '../../api/auth';
import { extractErrorMessage } from '../../api/errors';

interface AuthState {
  token: string | null;
  email: string | null;
  status: 'idle' | 'loading' | 'error';
  error: string | null;
}

const initialState: AuthState = {
  token: localStorage.getItem('ledgerly_token'),
  email: localStorage.getItem('ledgerly_email'),
  status: 'idle',
  error: null,
};

export const registerUser = createAsyncThunk(
  'auth/register',
  async (payload: { email: string; password: string; confirmPassword: string }, { rejectWithValue }) => {
    try {
      return await authApi.register(payload.email, payload.password, payload.confirmPassword);
    } catch (err) {
      return rejectWithValue(extractErrorMessage(err));
    }
  },
);

export const loginUser = createAsyncThunk(
  'auth/login',
  async (payload: { email: string; password: string }, { rejectWithValue }) => {
    try {
      return await authApi.login(payload.email, payload.password);
    } catch (err) {
      return rejectWithValue(extractErrorMessage(err));
    }
  },
);

const authSlice = createSlice({
  name: 'auth',
  initialState,
  reducers: {
    logout(state) {
      state.token = null;
      state.email = null;
      localStorage.removeItem('ledgerly_token');
      localStorage.removeItem('ledgerly_email');
    },
  },
  extraReducers: (builder) => {
    builder
      .addMatcher(
        (action) => action.type === registerUser.pending.type || action.type === loginUser.pending.type,
        (state) => {
          state.status = 'loading';
          state.error = null;
        },
      )
      .addMatcher(
        (action) => action.type === registerUser.fulfilled.type || action.type === loginUser.fulfilled.type,
        (state, action: ReturnType<typeof registerUser.fulfilled>) => {
          state.status = 'idle';
          state.token = action.payload.token;
          state.email = action.payload.email;
          localStorage.setItem('ledgerly_token', action.payload.token);
          localStorage.setItem('ledgerly_email', action.payload.email);
        },
      )
      .addMatcher(
        (action) => action.type === registerUser.rejected.type || action.type === loginUser.rejected.type,
        (state, action: { payload?: string }) => {
          state.status = 'error';
          state.error = action.payload ?? 'Authentication failed.';
        },
      );
  },
});

export const { logout } = authSlice.actions;
export default authSlice.reducer;
