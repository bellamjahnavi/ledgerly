import { useEffect, useState } from 'react';
import { useAppDispatch, useAppSelector } from '../app/hooks';
import { fetchCategories } from '../features/categories/categoriesSlice';
import {
  addTransaction,
  editTransaction,
  fetchTransactions,
  removeTransaction,
  setFilters,
} from '../features/transactions/transactionsSlice';
import { TransactionForm } from '../features/transactions/TransactionForm';
import { ImportTransactionsForm } from '../features/transactions/ImportTransactionsForm';
import { TransactionType, type Transaction, type TransactionInput } from '../types';

const typeLabel = (type: TransactionType) => (type === TransactionType.Income ? 'Income' : 'Expense');

export function TransactionsPage() {
  const dispatch = useAppDispatch();
  const { page, filters, status, error } = useAppSelector((state) => state.transactions);
  const { items: categories } = useAppSelector((state) => state.categories);

  const [showForm, setShowForm] = useState(false);
  const [showImport, setShowImport] = useState(false);
  const [editingTransaction, setEditingTransaction] = useState<Transaction | null>(null);

  useEffect(() => {
    dispatch(fetchCategories());
  }, [dispatch]);

  useEffect(() => {
    dispatch(fetchTransactions(filters));
  }, [dispatch, filters]);

  function refresh() {
    dispatch(fetchTransactions(filters));
  }

  async function handleCreate(input: TransactionInput) {
    const result = await dispatch(addTransaction(input));
    if (addTransaction.fulfilled.match(result)) {
      setShowForm(false);
      refresh();
    } else {
      throw new Error('Create failed');
    }
  }

  async function handleUpdate(input: TransactionInput) {
    if (!editingTransaction) return;
    const result = await dispatch(editTransaction({ id: editingTransaction.id, input }));
    if (editTransaction.fulfilled.match(result)) {
      setEditingTransaction(null);
      refresh();
    } else {
      throw new Error('Update failed');
    }
  }

  async function handleDelete(transaction: Transaction) {
    if (!window.confirm('Delete this transaction?')) return;
    await dispatch(removeTransaction(transaction.id));
    refresh();
  }

  const totalPages = page?.totalPages ?? 1;

  return (
    <div className="page">
      <div className="page-header">
        <h1>Transactions</h1>
        <div>
          <button onClick={() => setShowForm(true)}>+ New transaction</button>
          <button onClick={() => setShowImport(true)}>Import from CSV</button>
        </div>
      </div>

      {error && <p className="form-error">{error}</p>}

      <div className="filters">
        <label>
          From
          <input
            type="date"
            value={filters.startDate ?? ''}
            onChange={(e) => dispatch(setFilters({ startDate: e.target.value || undefined, page: 1 }))}
          />
        </label>
        <label>
          To
          <input
            type="date"
            value={filters.endDate ?? ''}
            onChange={(e) => dispatch(setFilters({ endDate: e.target.value || undefined, page: 1 }))}
          />
        </label>
        <label>
          Category
          <select
            value={filters.categoryId ?? ''}
            onChange={(e) =>
              dispatch(setFilters({ categoryId: e.target.value ? Number(e.target.value) : undefined, page: 1 }))
            }
          >
            <option value="">All</option>
            {categories.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
        </label>
        <label>
          Type
          <select
            value={filters.type ?? ''}
            onChange={(e) =>
              dispatch(
                setFilters({
                  type: e.target.value === '' ? undefined : (Number(e.target.value) as TransactionType),
                  page: 1,
                }),
              )
            }
          >
            <option value="">All</option>
            <option value={TransactionType.Income}>Income</option>
            <option value={TransactionType.Expense}>Expense</option>
          </select>
        </label>
      </div>

      {(showForm || editingTransaction) && (
        <div className="modal-overlay">
          <div className="modal">
            <TransactionForm
              categories={categories}
              initial={editingTransaction ?? undefined}
              onSubmit={editingTransaction ? handleUpdate : handleCreate}
              onCancel={() => {
                setShowForm(false);
                setEditingTransaction(null);
              }}
            />
          </div>
        </div>
      )}

      {showImport && (
        <div className="modal-overlay">
          <div className="modal modal-wide">
            <ImportTransactionsForm onDone={refresh} onClose={() => setShowImport(false)} />
          </div>
        </div>
      )}

      {status === 'loading' && <p>Loading transactions...</p>}

      <table className="data-table">
        <thead>
          <tr>
            <th>Date</th>
            <th>Type</th>
            <th>Category</th>
            <th>Description</th>
            <th>Payment</th>
            <th>Amount</th>
            <th>Balance</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          {page?.items.map((t) => (
            <tr key={t.id}>
              <td>{t.date.slice(0, 10)}</td>
              <td>{typeLabel(t.type)}</td>
              <td>{t.categoryName}</td>
              <td>{t.description}</td>
              <td>{t.paymentMethod}</td>
              <td className={t.type === TransactionType.Income ? 'amount-income' : 'amount-expense'}>
                {t.type === TransactionType.Income ? '+' : '-'}
                {t.amount.toFixed(2)}
              </td>
              <td>{t.runningBalance.toFixed(2)}</td>
              <td>
                <button onClick={() => setEditingTransaction(t)}>Edit</button>
                <button onClick={() => handleDelete(t)}>Delete</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      {page && page.items.length === 0 && <p>No transactions found for the selected filters.</p>}

      <div className="pagination">
        <button
          disabled={filters.page <= 1}
          onClick={() => dispatch(setFilters({ page: filters.page - 1 }))}
        >
          Previous
        </button>
        <span>
          Page {filters.page} of {Math.max(totalPages, 1)}
        </span>
        <button
          disabled={filters.page >= totalPages}
          onClick={() => dispatch(setFilters({ page: filters.page + 1 }))}
        >
          Next
        </button>
      </div>
    </div>
  );
}
