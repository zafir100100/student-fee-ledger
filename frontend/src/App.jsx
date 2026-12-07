import { useEffect, useState } from 'react';
import { get } from './api';
import AlertMessage from './components/AlertMessage';
import LoadingState from './components/LoadingState';
import SetupPage from './pages/SetupPage';
import AdmissionPage from './pages/AdmissionPage';
import StudentsPage from './pages/StudentsPage';
import StudentDetailsPage from './pages/StudentDetailsPage';
import DailyCollectionPage from './pages/DailyCollectionPage';

const navigationItems = [
  { id: 'setup', label: 'Setup' },
  { id: 'admission', label: 'Admission' },
  { id: 'students', label: 'Students' },
  { id: 'collection', label: 'Daily collection' },
];

export default function App() {
  const [branches, setBranches] = useState([]);
  const [selectedBranchId, setSelectedBranchId] = useState('');
  const [activePage, setActivePage] = useState('setup');
  const [activeStudentId, setActiveStudentId] = useState(null);
  const [loadingBranches, setLoadingBranches] = useState(true);
  const [branchError, setBranchError] = useState('');
  const [notice, setNotice] = useState('');

  const loadBranches = async (preferredBranchId = null) => {
    setLoadingBranches(true);
    setBranchError('');
    try {
      const result = await get('/branches');
      setBranches(result);
      const preferred = preferredBranchId && result.some((branch) => branch.id === preferredBranchId)
        ? String(preferredBranchId)
        : selectedBranchId && result.some((branch) => String(branch.id) === String(selectedBranchId))
          ? String(selectedBranchId)
          : result.length
            ? String(result[0].id)
            : '';
      setSelectedBranchId(preferred);
    } catch (requestError) {
      setBranchError(requestError.message);
    } finally {
      setLoadingBranches(false);
    }
  };

  useEffect(() => {
    loadBranches();
  }, []);

  const showNotice = (message) => {
    setNotice(message);
  };

  const openStudent = (studentId) => {
    setActiveStudentId(studentId);
    setActivePage('student-detail');
    setNotice('');
  };

  const backToStudents = () => {
    setActiveStudentId(null);
    setActivePage('students');
  };

  const selectPage = (pageId) => {
    setActiveStudentId(null);
    setActivePage(pageId);
    setNotice('');
  };

  return (
    <div className="app-shell">
      <header className="app-header">
        <div className="header-inner">
          <div className="brand-lockup">
            <div className="brand-mark">SL</div>
            <div>
              <div className="brand-name">Student Ledger</div>
              <div className="brand-caption">Fees, payments and reconciliation</div>
            </div>
          </div>
          <div className="branch-context">
            <label htmlFor="activeBranch">Cashier branch</label>
            {loadingBranches ? (
              <span className="branch-loading">Loading branches...</span>
            ) : (
              <select
                id="activeBranch"
                className="form-select form-select-sm"
                value={selectedBranchId}
                onChange={(event) => setSelectedBranchId(event.target.value)}
                disabled={branches.length === 0}
              >
                {branches.length === 0 ? <option value="">No branches yet</option> : branches.map((branch) => (
                  <option value={branch.id} key={branch.id}>{branch.name}</option>
                ))}
              </select>
            )}
          </div>
        </div>
      </header>

      <div className="app-body">
        <aside className="sidebar">
          <div className="sidebar-label">WORKSPACE</div>
          <nav className="main-navigation" aria-label="Main navigation">
            {navigationItems.map((item) => (
              <button
                className={`nav-item ${activePage === item.id || (activePage === 'student-detail' && item.id === 'students') ? 'active' : ''}`}
                type="button"
                key={item.id}
                onClick={() => selectPage(item.id)}
              >
                <span>{item.label}</span>
              </button>
            ))}
          </nav>
          <div className="sidebar-footnote">
            <span className="sidebar-footnote-title">Bangladesh time</span>
            <span>All ledger dates use Asia/Dhaka (UTC+6).</span>
          </div>
        </aside>

        <main className="main-content">
          {branchError && <AlertMessage message={branchError} type="danger" onClose={() => setBranchError('')} />}
          {notice && <AlertMessage message={notice} type="success" onClose={() => setNotice('')} />}

          {loadingBranches && branches.length === 0 ? (
            <LoadingState label="Connecting to the ledger..." />
          ) : activePage === 'setup' ? (
            <SetupPage
              branches={branches}
              onBranchCreated={loadBranches}
              onNotice={showNotice}
            />
          ) : activePage === 'admission' ? (
            <AdmissionPage
              branches={branches}
              selectedBranchId={selectedBranchId}
              onNotice={showNotice}
              onOpenStudent={openStudent}
            />
          ) : activePage === 'students' ? (
            <StudentsPage onOpenStudent={openStudent} />
          ) : activePage === 'student-detail' ? (
            <StudentDetailsPage
              studentId={activeStudentId}
              selectedBranchId={selectedBranchId}
              onBack={backToStudents}
              onNotice={showNotice}
            />
          ) : (
            <DailyCollectionPage branches={branches} selectedBranchId={selectedBranchId} />
          )}

          <footer className="app-footer">
            <span>Student Fee &amp; Due Ledger</span>
            <span>All amounts in Bangladeshi Taka (BDT)</span>
          </footer>
        </main>
      </div>
    </div>
  );
}
