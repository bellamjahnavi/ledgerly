import { useState, type FormEvent } from 'react';
import { useAppDispatch } from '../../app/hooks';
import { importTransactionsFile } from './transactionsSlice';
import type { ImportResult } from '../../types';

interface FileImportOutcome {
  fileName: string;
  result?: ImportResult;
  error?: string;
}

interface ImportTransactionsFormProps {
  onDone: () => void;
  onClose: () => void;
}

export function ImportTransactionsForm({ onDone, onClose }: ImportTransactionsFormProps) {
  const dispatch = useAppDispatch();
  const [files, setFiles] = useState<File[]>([]);
  const [year, setYear] = useState(new Date().getFullYear());
  const [paymentMethod, setPaymentMethod] = useState('Bank Transfer');
  const [importing, setImporting] = useState(false);
  const [outcomes, setOutcomes] = useState<FileImportOutcome[]>([]);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    if (files.length === 0) return;

    setImporting(true);
    setOutcomes([]);
    const results: FileImportOutcome[] = [];

    for (const file of files) {
      const action = await dispatch(importTransactionsFile({ file, year, paymentMethod }));
      if (importTransactionsFile.fulfilled.match(action)) {
        results.push({ fileName: file.name, result: action.payload });
      } else {
        results.push({ fileName: file.name, error: (action.payload as string) ?? 'Import failed.' });
      }
      setOutcomes([...results]);
    }

    setImporting(false);
    onDone();
  }

  const anyImported = outcomes.some((o) => (o.result?.importedCount ?? 0) > 0);

  return (
    <div className="transaction-form">
      <h2>Import transactions from CSV</h2>
      <p>
        Export each monthly tab from Google Sheets as a .csv file, then select all files for one year here. Every
        imported row is filed under the "Miscellaneous" category, with the sheet's original category/payee kept in
        the description.
      </p>

      <form onSubmit={handleSubmit}>
        <label>
          CSV file(s)
          <input
            type="file"
            accept=".csv"
            multiple
            onChange={(e) => setFiles(Array.from(e.target.files ?? []))}
            required
          />
        </label>

        <label>
          Year (applies to every date in this batch)
          <input
            type="number"
            min="1900"
            max="2100"
            value={year}
            onChange={(e) => setYear(Number(e.target.value))}
            required
          />
        </label>

        <label>
          Payment method (applies to every row in this batch)
          <input value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value)} required maxLength={50} />
        </label>

        <div className="form-actions">
          <button type="submit" disabled={importing || files.length === 0}>
            {importing ? 'Importing...' : `Import ${files.length || ''} file(s)`}
          </button>
          <button type="button" onClick={onClose} disabled={importing}>
            {anyImported ? 'Close' : 'Cancel'}
          </button>
        </div>
      </form>

      {outcomes.length > 0 && (
        <div className="import-results">
          {outcomes.map((outcome) => (
            <div key={outcome.fileName} className="import-result-card">
              <strong>{outcome.fileName}</strong>
              {outcome.error && <p className="form-error">{outcome.error}</p>}
              {outcome.result && (
                <>
                  <p>
                    Imported {outcome.result.importedCount}, skipped {outcome.result.skippedCount}. Debits{' '}
                    {outcome.result.totalDebits.toFixed(2)}, credits {outcome.result.totalCredits.toFixed(2)}, net{' '}
                    {outcome.result.netChange >= 0 ? '+' : ''}
                    {outcome.result.netChange.toFixed(2)}.
                  </p>
                  {outcome.result.skippedRows.length > 0 && (
                    <ul>
                      {outcome.result.skippedRows.map((row) => (
                        <li key={row.rowNumber}>
                          Row {row.rowNumber}: {row.reason} ({row.rawSummary})
                        </li>
                      ))}
                    </ul>
                  )}
                </>
              )}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
