import { useEffect, useState } from 'react';
import { get } from '../api';
import { formatMoney } from '../format';
import AlertMessage from '../components/AlertMessage';
import LoadingState from '../components/LoadingState';

export default function StudentsPage({ onOpenStudent }) {
  const [search, setSearch] = useState('');
  const [activeSearch, setActiveSearch] = useState('');
  const [students, setStudents] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadStudents = async (term = '') => {
    setLoading(true);
    setError('');
    try {
      const result = await get(`/students${term ? `?search=${encodeURIComponent(term)}` : ''}`);
      setStudents(result);
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadStudents();
  }, []);

  const submitSearch = (event) => {
    event.preventDefault();
    setActiveSearch(search.trim());
    loadStudents(search.trim());
  };

  return (
    <div className="page-stack">
      <div className="page-heading-row">
        <div>
          <p className="eyebrow">STUDENT RECORDS</p>
          <h1 className="page-title">Students</h1>
          <p className="page-subtitle">Search admissions and open a student's full fee ledger.</p>
        </div>
        <div className="total-student-count">
          <strong>{students.length}</strong>
          <span>{activeSearch ? 'matching records' : 'records shown'}</span>
        </div>
      </div>

      <AlertMessage message={error} onClose={() => setError('')} />

      <section className="surface-card">
        <form className="search-form" onSubmit={submitSearch}>
          <div className="search-field">
            <label className="form-label" htmlFor="studentSearch">Search by name or mobile number</label>
            <input
              id="studentSearch"
              className="form-control"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Type a student name or mobile number"
            />
          </div>
          <button className="btn btn-primary" type="submit" disabled={loading}>Search students</button>
          {activeSearch && (
            <button
              className="btn btn-light"
              type="button"
              onClick={() => {
                setSearch('');
                setActiveSearch('');
                loadStudents('');
              }}
            >
              Clear
            </button>
          )}
        </form>

        {loading ? <LoadingState label="Loading student records..." /> : students.length === 0 ? (
          <div className="empty-panel compact-empty">
            <h2>No students found</h2>
            <p>{activeSearch ? 'Try a different name or mobile number.' : 'Student admissions will appear here.'}</p>
          </div>
        ) : (
          <div className="table-responsive">
            <table className="table ledger-table align-middle mb-0">
              <thead>
                <tr>
                  <th>Student</th>
                  <th>Program</th>
                  <th>Admission branch</th>
                  <th className="text-end">Payable</th>
                  <th className="text-end">Paid</th>
                  <th className="text-end">Due</th>
                  <th className="text-end"> </th>
                </tr>
              </thead>
              <tbody>
                {students.map((student) => (
                  <tr key={student.id}>
                    <td>
                      <strong className="table-primary-text">{student.fullName}</strong>
                      <span className="table-secondary-text">{student.phone}</span>
                    </td>
                    <td>{student.programName}</td>
                    <td>{student.admissionBranchName}</td>
                    <td className="text-end amount-cell">{formatMoney(student.totalPayable)}</td>
                    <td className="text-end amount-cell">{formatMoney(student.totalPaid)}</td>
                    <td className="text-end">
                      <span className={`due-pill ${student.due > 0 ? 'due-open' : 'due-clear'}`}>
                        {formatMoney(student.due)}
                      </span>
                    </td>
                    <td className="text-end">
                      <button className="btn btn-sm btn-outline-primary" onClick={() => onOpenStudent(student.id)}>
                        View ledger
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
