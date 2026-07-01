import { createAsyncThunk, createSlice } from '@reduxjs/toolkit';
import * as categoriesApi from '../../api/categories';
import { extractErrorMessage } from '../../api/errors';
import type { Category } from '../../types';

interface CategoriesState {
  items: Category[];
  status: 'idle' | 'loading' | 'error';
  error: string | null;
}

const initialState: CategoriesState = {
  items: [],
  status: 'idle',
  error: null,
};

export const fetchCategories = createAsyncThunk('categories/fetchAll', async (_, { rejectWithValue }) => {
  try {
    return await categoriesApi.getCategories();
  } catch (err) {
    return rejectWithValue(extractErrorMessage(err));
  }
});

export const addCategory = createAsyncThunk(
  'categories/add',
  async (name: string, { rejectWithValue }) => {
    try {
      return await categoriesApi.createCategory(name);
    } catch (err) {
      return rejectWithValue(extractErrorMessage(err));
    }
  },
);

export const renameCategory = createAsyncThunk(
  'categories/rename',
  async (payload: { id: number; name: string }, { rejectWithValue }) => {
    try {
      return await categoriesApi.updateCategory(payload.id, payload.name);
    } catch (err) {
      return rejectWithValue(extractErrorMessage(err));
    }
  },
);

export const removeCategory = createAsyncThunk(
  'categories/remove',
  async (id: number, { rejectWithValue }) => {
    try {
      await categoriesApi.deleteCategory(id);
      return id;
    } catch (err) {
      return rejectWithValue(extractErrorMessage(err));
    }
  },
);

const categoriesSlice = createSlice({
  name: 'categories',
  initialState,
  reducers: {},
  extraReducers: (builder) => {
    builder
      .addCase(fetchCategories.pending, (state) => {
        state.status = 'loading';
        state.error = null;
      })
      .addCase(fetchCategories.fulfilled, (state, action) => {
        state.status = 'idle';
        state.items = action.payload;
      })
      .addCase(fetchCategories.rejected, (state, action) => {
        state.status = 'error';
        state.error = (action.payload as string) ?? 'Failed to load categories.';
      })
      .addCase(addCategory.fulfilled, (state, action) => {
        state.items.push(action.payload);
        state.items.sort((a, b) => a.name.localeCompare(b.name));
      })
      .addCase(renameCategory.fulfilled, (state, action) => {
        const index = state.items.findIndex((c) => c.id === action.payload.id);
        if (index !== -1) state.items[index] = action.payload;
      })
      .addCase(removeCategory.fulfilled, (state, action) => {
        state.items = state.items.filter((c) => c.id !== action.payload);
      })
      .addMatcher(
        (action) =>
          [addCategory.rejected.type, renameCategory.rejected.type, removeCategory.rejected.type].includes(
            action.type,
          ),
        (state, action: { payload?: string }) => {
          state.error = action.payload ?? 'Category operation failed.';
        },
      );
  },
});

export default categoriesSlice.reducer;
