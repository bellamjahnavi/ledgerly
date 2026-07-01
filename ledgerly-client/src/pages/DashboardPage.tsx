import { useEffect, useState } from 'react';
import { Cell, Legend, Pie, PieChart, ResponsiveContainer, Tooltip } from 'recharts';
import { useAppDispatch, useAppSelector } from '../app/hooks';
import { fetchDashboardSummary } from '../features/dashboard/dashboardSlice';
import { TransactionType } from '../types';

const COLORS = ['#2563eb', '#16a34a', '#dc2626', '#d97706', '#7c3aed', '#0891b2', '#db2777', '#65a30d'];

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

export function DashboardPage() {
  const dispatch = useAppDispatch();
  const { summary, status, error } = useAppSelector((state) => state.dashboard);
  const now = new Date();
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);

  useEffect(() => {
    dispatch(fetchDashboardSummary({ year, month }));
  }, [dispatch, year, month]);

  function changeMonth(delta: number) {
    let newMonth = month + delta;
    let newYear = year;
    if (newMonth < 1) {
      newMonth = 12;
      newYear -= 1;
    } else if (newMonth > 12) {
      newMonth = 1;
      newYear += 1;
    }
    setMonth(newMonth);
    setYear(newYear);
  }

  const expenseBreakdown = summary?.categoryBreakdown.filter((b) => b.type === TransactionType.Expense) ?? [];

  return (
    <div className="page">
      <h1>Dashboard</h1>
      {error && <p className="form-error">{error}</p>}
      {status === 'loading' && <p>Loading dashboard...</p>}

      <div className="summary-cards">
        <div className="card">
          <h3>Running Balance</h3>
          <p className="card-value">{summary ? summary.runningBalance.toFixed(2) : '--'}</p>
        </div>
        <div className="card">
          <h3>Monthly Income</h3>
          <p className="card-value amount-income">{summary ? summary.monthlyIncome.toFixed(2) : '--'}</p>
        </div>
        <div className="card">
          <h3>Monthly Expense</h3>
          <p className="card-value amount-expense">{summary ? summary.monthlyExpense.toFixed(2) : '--'}</p>
        </div>
      </div>

      <div className="month-nav">
        <button onClick={() => changeMonth(-1)}>&lt; Prev</button>
        <span>
          {MONTH_NAMES[month - 1]} {year}
        </span>
        <button onClick={() => changeMonth(1)}>Next &gt;</button>
      </div>

      <h2>Expense breakdown by category</h2>
      {expenseBreakdown.length === 0 ? (
        <p>No expenses recorded for this month.</p>
      ) : (
        <ResponsiveContainer width="100%" height={320}>
          <PieChart>
            <Pie
              data={expenseBreakdown}
              dataKey="total"
              nameKey="categoryName"
              cx="50%"
              cy="50%"
              outerRadius={120}
              label={(entry) => `${entry.name}: ${Number(entry.value).toFixed(0)}`}
            >
              {expenseBreakdown.map((entry, index) => (
                <Cell key={entry.categoryId} fill={COLORS[index % COLORS.length]} />
              ))}
            </Pie>
            <Tooltip formatter={(value) => Number(value).toFixed(2)} />
            <Legend />
          </PieChart>
        </ResponsiveContainer>
      )}
    </div>
  );
}
