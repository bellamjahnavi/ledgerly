import { useState, type FormEvent } from 'react';
import { TransactionType, type Category, type Transaction, type TransactionInput } from '../../types';

const PAYMENT_METHODS = ['Cash', 'Card', 'Bank Transfer', 'Other'];

function toDateInputValue(date: string) {
  return date.slice(0, 10);
}

interface TransactionFormProps {
  categories: Category[];
  initial?: Transaction;
  onSubmit: (input: TransactionInput) => Promise<unknown>;
  onCancel: () => void;
}

export function TransactionForm({ categories, initial, onSubmit, onCancel }: TransactionFormProps) {
  const [date, setDate] = useState(initial ? toDateInputValue(initial.date) : new Date().toISOString().slice(0, 10));
  const [amount, setAmount] = useState(initial ? String(initial.amount) : '');
  const [type, setType] = useState<TransactionType>(initial ? initial.type : TransactionType.Expense);
  const [categoryId, setCategoryId] = useState<number>(initial ? initial.categoryId : categories[0]?.id ?? 0);
  const [paymentMethod, setPaymentMethod] = useState(initial ? initial.paymentMethod : PAYMENT_METHODS[0]);
  const [description, setDescription] = useState(initial?.description ?? '');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setSubmitting(true);
    setError(null);
    try {
      await onSubmit({
        date,
        amount: Number(amount),
        type,
        categoryId,
        paymentMethod,
        description: description.trim() || undefined,
      });
    } catch {
      setError('Failed to save transaction.');
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <form className="transaction-form" onSubmit={handleSubmit}>
      <h2>{initial ? 'Edit transaction' : 'New transaction'}</h2>
      {error && <p className="form-error">{error}</p>}

      <label>
        Date
        <input type="date" value={date} onChange={(e) => setDate(e.target.value)} required />
      </label>

      <label>
        Type
        <select value={type} onChange={(e) => setType(Number(e.target.value) as TransactionType)}>
          <option value={TransactionType.Expense}>Expense</option>
          <option value={TransactionType.Income}>Income</option>
        </select>
      </label>

      <label>
        Amount
        <input
          type="number"
          min="0.01"
          step="0.01"
          value={amount}
          onChange={(e) => setAmount(e.target.value)}
          required
        />
      </label>

      <label>
        Category
        <select value={categoryId} onChange={(e) => setCategoryId(Number(e.target.value))} required>
          {categories.map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
        </select>
      </label>

      <label>
        Payment method
        <select value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value)}>
          {PAYMENT_METHODS.map((m) => (
            <option key={m} value={m}>
              {m}
            </option>
          ))}
        </select>
      </label>

      <label>
        Description
        <input value={description} onChange={(e) => setDescription(e.target.value)} maxLength={500} />
      </label>

      <div className="form-actions">
        <button type="submit" disabled={submitting}>
          {submitting ? 'Saving...' : 'Save'}
        </button>
        <button type="button" onClick={onCancel} disabled={submitting}>
          Cancel
        </button>
      </div>
    </form>
  );
}
