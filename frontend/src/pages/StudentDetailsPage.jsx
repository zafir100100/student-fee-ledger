import { useEffect, useRef, useState } from 'react';
import { get, post } from '../api';
import { formatBangladeshDateTime, formatMoney, toBangladeshOffsetIso } from '../format';
import AlertMessage from '../components/AlertMessage';
import LoadingState from '../components/LoadingState';

export default function StudentDetailsPage({ studentId, selectedBranchId, onBack, onNotice }) {
  const [student, setStudent] = useState(null);
  const [amount, setAmount] = useState('');
  const [receivedAt, setReceivedAt] = useState('');
  const [reverseFor, setReverseFor] = useState(null);
  const [reverseReason, setReverseReason] = useState('');
  const [loading, setLoading] = useState(true);
  const [pendingAction, setPendingAction] = useState('');
  const [error, setError] = useState('');
  const paymentInFlight = useRef(false);
  const reversalInFlight = useRef(new Set());

  const loadStudent = async () => {
    setLoading(true);
    try {
      const result = await get(`/students/${studentId}`);
      setStudent(result);
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadStudent();
  }, [studentId]);

  const submitPayment = async (event) => {
    event.preventDefault();
    if (paymentInFlight.current) return;
    setError('');
    if (!selectedBranchId) {
      setError('Select the cashier branch in the header before receiving money.');
      return;
    }
    if (!Number.isSafeInteger(Number(amount)) || Number(amount) <= 0) {
      setError('Enter a positive whole amount in BDT.');
      return;
    }
    if (Number(amount) > student.due) {
      setError(`Payment exceeds the current due of ${formatMoney(student.due)}.`);
      return;
    }

    paymentInFlight.current = true;
    setPendingAction('payment');
    try {
      const payment = await post(`/students/${studentId}/payments`, {
        branchId: Number(selectedBranchId),
        amount: Number(amount),
        receivedAt: toBangladeshOffsetIso(receivedAt),
      });
      setAmount('');
      setReceivedAt('');
      await loadStudent();
      onNotice(`Payment recorded. Receipt number: ${payment.receiptNumber}.`);
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      paymentInFlight.current = false;
      setPendingAction('');
    }
  };

  const submitReversal = async (paymentId) => {
    if (reversalInFlight.current.has(paymentId)) return;
    setError('');
    if (!reverseReason.trim()) {
      setError('Enter a reason before reversing this payment.');
      return;
    }

    reversalInFlight.current.add(paymentId);
    setPendingAction(`reversal-${paymentId}`);
    try {
      const reversal = await post(`/payments/${paymentId}/reversal`, {
        reason: reverseReason.trim(),
      });
      setReverseFor(null);
      setReverseReason('');
      await loadStudent();
      onNotice(`Receipt reversal saved for ${reversal.amount.toLocaleString('en-BD')} BDT.`);
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      reversalInFlight.current.delete(paymentId);
      setPendingAction('');
    }
  };

  if (loading && !student) return <LoadingState label="Loading student ledger..." />;
  if (!student) {
    return (
      <div className="page-stack">
        <AlertMessage message={error || 'The student ledger could not be loaded.'} />
        <button className="btn btn-outline-secondary align-self-start" onClick={onBack}>Back to students</button>
      </div>
    );
  }

  return (
    <div className="page-stack">
      <div className="detail-topline">
        <button className="btn btn-sm btn-light" onClick={onBack}>Back to students</button>
        <span className="detail-created">Admitted {formatBangladeshDateTime(student.createdAtUtc)}</span>
      </div>
      <div className="page-heading-row align-items-start">
        <div>
          <p className="eyebrow">STUDENT LEDGER</p>
          <h1 className="page-title">{student.fullName}</h1>
          <p className="page-subtitle">{student.phone} · {student.programName} · {student.admissionBranchName}</p>
        </div>
        <span className={`due-pill due-large ${student.due > 0 ? 'due-open' : 'due-clear'}`}>
          {student.due > 0 ? `${formatMoney(student.due)} due` : 'Paid in full'}
        </span>
      </div>

      <AlertMessage message={error} onClose={() => setError('')} />

      <div className="summary-stat-grid">
        <div className="summary-stat">
          <span>Total fee</span>
          <strong>{formatMoney(student.totalFee)}</strong>
        </div>
        <div className="summary-stat">
          <span>Discount ({student.discountPercent}%)</span>
          <strong className="discount-text">−{formatMoney(student.totalDiscount)}</strong>
        </div>
        <div className="summary-stat">
          <span>Total payable</span>
          <strong>{formatMoney(student.totalPayable)}</strong>
        </div>
        <div className="summary-stat">
          <span>Total received</span>
          <strong>{formatMoney(student.totalPaid)}</strong>
        </div>
      </div>

      <div className="row g-4 align-items-start">
        <div className="col-12 col-xl-7">
          <section className="surface-card">
            <div className="section-heading">
              <div>
                <h2>Course fee breakdown</h2>
                <p>These are the immutable fees recorded at admission.</p>
              </div>
            </div>
            <div className="table-responsive">
              <table className="table ledger-table align-middle mb-0">
                <thead><tr><th>Course</th><th className="text-end">Fee</th><th className="text-end">Discount</th><th className="text-end">Payable</th></tr></thead>
                <tbody>
                  {student.courses.map((course) => (
                    <tr key={course.courseId}>
                      <td>{course.courseName}</td>
                      <td className="text-end amount-cell">{formatMoney(course.fee)}</td>
                      <td className="text-end amount-cell discount-text">−{formatMoney(course.discount)}</td>
                      <td className="text-end amount-cell">{formatMoney(course.payable)}</td>
                    </tr>
                  ))}
                </tbody>
                <tfoot>
                  <tr>
                    <th>Total</th>
                    <th className="text-end">{formatMoney(student.totalFee)}</th>
                    <th className="text-end discount-text">−{formatMoney(student.totalDiscount)}</th>
                    <th className="text-end">{formatMoney(student.totalPayable)}</th>
                  </tr>
                </tfoot>
              </table>
            </div>
          </section>
        </div>

        <div className="col-12 col-xl-5">
          <section className="surface-card payment-entry-card">
            <div className="section-heading">
              <div>
                <h2>Receive payment</h2>
                <p>Collected by the active cashier branch.</p>
              </div>
            </div>
            {!selectedBranchId ? (
              <AlertMessage message="Select a cashier branch in the header to receive a payment." type="warning" />
            ) : student.due <= 0 ? (
              <div className="paid-state">This student has no outstanding due.</div>
            ) : (
              <form className="form-grid" onSubmit={submitPayment}>
                <div className="active-branch-note">
                  <span>Receiving branch</span>
                  <strong>Selected in the page header</strong>
                </div>
                <div>
                  <label className="form-label" htmlFor="paymentAmount">Amount (BDT)</label>
                  <input
                    id="paymentAmount"
                    className="form-control form-control-lg"
                    type="number"
                    min="1"
                    max={student.due}
                    step="1"
                    value={amount}
                    onChange={(event) => setAmount(event.target.value)}
                    placeholder="Enter amount"
                    required
                  />
                  <div className="form-hint">Remaining due: {formatMoney(student.due)}</div>
                </div>
                <div>
                  <label className="form-label" htmlFor="receivedAt">Received time <span className="optional-label">Optional</span></label>
                  <input
                    id="receivedAt"
                    className="form-control"
                    type="datetime-local"
                    value={receivedAt}
                    onChange={(event) => setReceivedAt(event.target.value)}
                  />
                  <div className="form-hint">Entered and displayed in Bangladesh time (UTC+6).</div>
                </div>
                <button className="btn btn-primary btn-lg" type="submit" disabled={pendingAction !== '' || !amount}>
                  {pendingAction === 'payment' ? 'Recording payment...' : 'Receive payment'}
                </button>
              </form>
            )}
          </section>
        </div>
      </div>

      <section className="surface-card">
        <div className="section-heading">
          <div>
            <h2>Payment and reversal history</h2>
            <p>Receipts remain in the ledger permanently. Incorrect payments are reversed, never deleted.</p>
          </div>
          <span className="count-label">{student.payments.length} payments</span>
        </div>
        {student.payments.length === 0 ? (
          <p className="empty-copy">No payments have been received for this student.</p>
        ) : (
          <div className="table-responsive">
            <table className="table ledger-table align-middle mb-0">
              <thead>
                <tr><th>Receipt</th><th>Received at</th><th>Branch</th><th className="text-end">Amount</th><th>Status / reversal</th><th className="text-end">Action</th></tr>
              </thead>
              <tbody>
                {student.payments.map((payment) => (
                  <tr key={payment.id}>
                    <td><strong className="receipt-number">{payment.receiptNumber}</strong></td>
                    <td>{formatBangladeshDateTime(payment.receivedAtUtc)}</td>
                    <td>{payment.branchName}</td>
                    <td className="text-end amount-cell">{formatMoney(payment.amount)}</td>
                    <td>
                      {payment.reversal ? (
                        <div className="reversal-details">
                          <span className="status-tag status-reversed">Reversed</span>
                          <span>{formatBangladeshDateTime(payment.reversal.reversedAtUtc)}</span>
                          <small>{payment.reversal.reason}</small>
                        </div>
                      ) : (
                        <span className="status-tag status-active">Active</span>
                      )}
                    </td>
                    <td className="text-end">
                      {!payment.reversal && (
                        <button
                          className="btn btn-sm btn-outline-danger"
                          type="button"
                          onClick={() => {
                            setReverseFor(reverseFor === payment.id ? null : payment.id);
                            setReverseReason('');
                          }}
                          disabled={pendingAction !== ''}
                        >
                          {reverseFor === payment.id ? 'Close' : 'Reverse'}
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {reverseFor !== null && (
          <div className="reverse-form-panel">
            <div>
              <h3 className="small-heading">Reverse receipt</h3>
              <p className="muted-copy">The reversal will be recorded against the original payment branch.</p>
            </div>
            <label className="form-label" htmlFor="reverseReason">Reason for reversal</label>
            <textarea
              id="reverseReason"
              className="form-control"
              rows="2"
              maxLength={500}
              value={reverseReason}
              onChange={(event) => setReverseReason(event.target.value)}
              placeholder="Explain why this receipt is being reversed"
            />
            <div className="d-flex justify-content-end gap-2 mt-3">
              <button className="btn btn-light" type="button" onClick={() => setReverseFor(null)} disabled={pendingAction !== ''}>Cancel</button>
              <button
                className="btn btn-danger"
                type="button"
                onClick={() => submitReversal(reverseFor)}
                disabled={pendingAction !== '' || !reverseReason.trim()}
              >
                {pendingAction === `reversal-${reverseFor}` ? 'Reversing...' : 'Confirm reversal'}
              </button>
            </div>
          </div>
        )}
      </section>
    </div>
  );
}
