import { useEffect, useState } from 'react';
import { get } from '../api';
import { bangladeshToday, formatBangladeshDateTime, formatMoney } from '../format';
import AlertMessage from '../components/AlertMessage';
import LoadingState from '../components/LoadingState';

export default function DailyCollectionPage({ branches, selectedBranchId }) {
  const [date, setDate] = useState(bangladeshToday());
  const [report, setReport] = useState(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const loadReport = async () => {
    if (!selectedBranchId || !date) return;
    setLoading(true);
    setError('');
    try {
      const result = await get(`/branches/${selectedBranchId}/collections?date=${encodeURIComponent(date)}`);
      setReport(result);
    } catch (requestError) {
      setReport(null);
      setError(requestError.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadReport();
  }, [selectedBranchId, date]);

  return (
    <div className="page-stack">
      <div>
        <p className="eyebrow">CASH RECONCILIATION</p>
        <h1 className="page-title">Daily collection</h1>
        <p className="page-subtitle">Payments are grouped by received date; reversals are grouped by the date they were made.</p>
      </div>

      <AlertMessage message={error} onClose={() => setError('')} />

      {branches.length === 0 ? (
        <div className="empty-panel"><h2>No branches available</h2><p>Create a branch to start recording collections.</p></div>
      ) : (
        <>
          <section className="surface-card report-filter-card">
            <div>
              <label className="form-label" htmlFor="collectionDate">Collection date</label>
              <input
                id="collectionDate"
                className="form-control"
                type="date"
                value={date}
                onChange={(event) => setDate(event.target.value)}
              />
            </div>
            <div className="report-filter-note">
              <span>Active branch</span>
              <strong>{branches.find((branch) => branch.id === Number(selectedBranchId))?.name || 'Select a branch above'}</strong>
            </div>
            <button className="btn btn-outline-primary" onClick={loadReport} disabled={loading || !selectedBranchId}>
              Refresh report
            </button>
          </section>

          {loading ? <LoadingState label="Loading collection report..." /> : report && (
            <>
              <div className="summary-stat-grid collection-stat-grid">
                <div className="summary-stat">
                  <span>Payments received</span>
                  <strong>{formatMoney(report.paymentTotal)}</strong>
                </div>
                <div className="summary-stat">
                  <span>Reversals today</span>
                  <strong className="discount-text">−{formatMoney(report.reversalTotal)}</strong>
                </div>
                <div className="summary-stat net-stat">
                  <span>Net collection</span>
                  <strong>{formatMoney(report.netCollection)}</strong>
                </div>
              </div>

              <section className="surface-card">
                <div className="section-heading">
                  <div>
                    <h2>{report.branchName}</h2>
                    <p>{report.date} · Bangladesh time (Asia/Dhaka)</p>
                  </div>
                  <span className="count-label">{report.entries.length} entries</span>
                </div>
                {report.entries.length === 0 ? (
                  <p className="empty-copy">There were no payments or reversals for this branch on this date.</p>
                ) : (
                  <div className="table-responsive">
                    <table className="table ledger-table align-middle mb-0">
                      <thead><tr><th>Type</th><th>Time (BDT)</th><th>Student</th><th>Receipt</th><th>Reason</th><th className="text-end">Amount</th></tr></thead>
                      <tbody>
                        {report.entries.map((entry, index) => (
                          <tr key={`${entry.type}-${entry.receiptNumber}-${index}`}>
                            <td><span className={`status-tag ${entry.type === 'Payment' ? 'status-active' : 'status-reversed'}`}>{entry.type}</span></td>
                            <td>{formatBangladeshDateTime(entry.occurredAtUtc)}</td>
                            <td>{entry.studentName}</td>
                            <td><strong className="receipt-number">{entry.receiptNumber}</strong></td>
                            <td className="reason-cell">{entry.reason || '—'}</td>
                            <td className={`text-end amount-cell ${entry.type === 'Reversal' ? 'discount-text' : ''}`}>
                              {entry.type === 'Reversal' ? '−' : ''}{formatMoney(entry.amount)}
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </section>
            </>
          )}
        </>
      )}
    </div>
  );
}
