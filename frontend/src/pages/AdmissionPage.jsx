import { useEffect, useMemo, useState } from 'react';
import { get, post } from '../api';
import { allocateCourseDiscount, calculateDiscount, formatMoney } from '../format';
import AlertMessage from '../components/AlertMessage';
import LoadingState from '../components/LoadingState';

export default function AdmissionPage({ branches, selectedBranchId, onNotice, onOpenStudent }) {
  const [programs, setPrograms] = useState([]);
  const [programId, setProgramId] = useState('');
  const [selectedCourseIds, setSelectedCourseIds] = useState([]);
  const [fullName, setFullName] = useState('');
  const [phone, setPhone] = useState('');
  const [discountPercent, setDiscountPercent] = useState('0');
  const [loadingPrograms, setLoadingPrograms] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    const loadPrograms = async () => {
      setLoadingPrograms(true);
      try {
        const result = await get('/programs');
        setPrograms(result);
        if (result.length) setProgramId(String(result[0].id));
      } catch (requestError) {
        setError(requestError.message);
      } finally {
        setLoadingPrograms(false);
      }
    };
    loadPrograms();
  }, []);

  const selectedProgram = programs.find((program) => program.id === Number(programId));
  const selectedCourses = (selectedProgram?.courses || [])
    .filter((course) => selectedCourseIds.includes(course.id));
  const totalFee = selectedCourses.reduce((sum, course) => sum + Number(course.feeAmount), 0);
  const parsedDiscount = Number(discountPercent);
  const discountIsValid = /^\d+(\.\d{0,2})?$/.test(discountPercent.trim())
    && Number.isFinite(parsedDiscount)
    && parsedDiscount >= 0
    && parsedDiscount <= 100;
  const totalDiscount = discountIsValid ? calculateDiscount(totalFee, parsedDiscount) : 0;
  const courseBreakdown = useMemo(
    () => allocateCourseDiscount(selectedCourses, totalDiscount),
    [selectedCourses, totalDiscount],
  );
  const totalPayable = totalFee - totalDiscount;

  const changeProgram = (value) => {
    setProgramId(value);
    setSelectedCourseIds([]);
  };

  const toggleCourse = (courseId) => {
    setSelectedCourseIds((current) => current.includes(courseId)
      ? current.filter((id) => id !== courseId)
      : [...current, courseId]);
  };

  const submitAdmission = async (event) => {
    event.preventDefault();
    setError('');
    if (!selectedBranchId) {
      setError('Create and select an admission branch before registering a student.');
      return;
    }
    if (!selectedCourseIds.length) {
      setError('Select at least one course.');
      return;
    }
    if (!discountIsValid) {
      setError('Discount must be between 0 and 100 with no more than two decimal places.');
      return;
    }

    setSaving(true);
    try {
      const student = await post('/students', {
        fullName,
        phone,
        admissionBranchId: Number(selectedBranchId),
        programId: Number(programId),
        courseIds: selectedCourseIds,
        discountPercent: parsedDiscount,
      });
      onNotice(`Admission saved for ${student.fullName}. Payable: ${formatMoney(student.totalPayable)}.`);
      setFullName('');
      setPhone('');
      setDiscountPercent('0');
      setSelectedCourseIds([]);
      onOpenStudent(student.id);
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      setSaving(false);
    }
  };

  if (loadingPrograms) return <LoadingState label="Loading admission options..." />;

  return (
    <div className="page-stack">
      <div>
        <p className="eyebrow">NEW ENROLLMENT</p>
        <h1 className="page-title">Student admission</h1>
        <p className="page-subtitle">Select courses and apply a single discount to the combined course fee.</p>
      </div>

      <AlertMessage message={error} onClose={() => setError('')} />

      {branches.length === 0 ? (
        <div className="empty-panel">
          <h2>Create a branch first</h2>
          <p>An admission must be linked to the branch where the student enrolls.</p>
        </div>
      ) : programs.length === 0 ? (
        <div className="empty-panel">
          <h2>Create a program first</h2>
          <p>Add a program and at least one course from the Setup page.</p>
        </div>
      ) : (
        <form onSubmit={submitAdmission} className="row g-4 align-items-start">
          <div className="col-12 col-xl-7">
            <section className="surface-card">
              <div className="section-heading">
                <div>
                  <h2>Student information</h2>
                  <p>Admission branch follows the active cashier branch shown in the header.</p>
                </div>
              </div>
              <div className="form-grid two-column">
                <div>
                  <label className="form-label" htmlFor="studentName">Student name</label>
                  <input
                    id="studentName"
                    className="form-control"
                    value={fullName}
                    onChange={(event) => setFullName(event.target.value)}
                    maxLength={180}
                    autoComplete="name"
                    required
                  />
                </div>
                <div>
                  <label className="form-label" htmlFor="studentPhone">Mobile number</label>
                  <input
                    id="studentPhone"
                    className="form-control"
                    value={phone}
                    onChange={(event) => setPhone(event.target.value)}
                    maxLength={40}
                    autoComplete="tel"
                    placeholder="01XXXXXXXXX"
                    required
                  />
                </div>
                <div className="full-span">
                  <label className="form-label" htmlFor="admissionProgram">Program</label>
                  <select
                    id="admissionProgram"
                    className="form-select"
                    value={programId}
                    onChange={(event) => changeProgram(event.target.value)}
                    required
                  >
                    {programs.map((program) => (
                      <option value={program.id} key={program.id}>{program.name}</option>
                    ))}
                  </select>
                </div>
              </div>

              <div className="list-divider" />
              <div className="section-subhead mb-3">
                <div>
                  <h3 className="small-heading mb-1">Choose courses</h3>
                  <p className="muted-copy mb-0">Select one or more courses for this admission.</p>
                </div>
                <span className="count-label">{selectedCourseIds.length} selected</span>
              </div>
              <div className="course-choice-list">
                {(selectedProgram?.courses || []).map((course) => (
                  <label className={`course-choice ${selectedCourseIds.includes(course.id) ? 'selected' : ''}`} key={course.id}>
                    <input
                      type="checkbox"
                      checked={selectedCourseIds.includes(course.id)}
                      onChange={() => toggleCourse(course.id)}
                    />
                    <span className="course-choice-name">{course.name}</span>
                    <span className="course-choice-fee">{formatMoney(course.feeAmount)}</span>
                  </label>
                ))}
              </div>

              <div className="discount-input-wrap mt-4">
                <div>
                  <label className="form-label" htmlFor="discountPercent">Discount (%)</label>
                  <p className="muted-copy mb-0">Use up to two decimal places.</p>
                </div>
                <div className="input-group discount-input">
                  <input
                    id="discountPercent"
                    className="form-control"
                    type="number"
                    min="0"
                    max="100"
                    step="0.01"
                    value={discountPercent}
                    onChange={(event) => setDiscountPercent(event.target.value)}
                  />
                  <span className="input-group-text">%</span>
                </div>
              </div>
              {!discountIsValid && <p className="field-error">Enter a valid discount from 0 to 100 with at most two decimal places.</p>}
              <button className="btn btn-primary mt-4" type="submit" disabled={saving || !discountIsValid}>
                {saving ? 'Saving admission...' : 'Save admission'}
              </button>
            </section>
          </div>

          <div className="col-12 col-xl-5">
            <section className="surface-card summary-card">
              <div className="section-heading">
                <div>
                  <h2>Admission summary</h2>
                  <p>Calculated using current course fees.</p>
                </div>
              </div>
              {courseBreakdown.length === 0 ? (
                <p className="empty-copy">Choose courses to see the fee breakdown.</p>
              ) : (
                <>
                  <div className="fee-breakdown-list">
                    {courseBreakdown.map((course) => (
                      <div className="fee-breakdown-row" key={course.id}>
                        <div>
                          <strong>{course.name}</strong>
                          <span>{formatMoney(course.feeAmount)} fee · {formatMoney(course.discount)} discount</span>
                        </div>
                        <strong>{formatMoney(course.payable)}</strong>
                      </div>
                    ))}
                  </div>
                  <div className="summary-totals">
                    <div><span>Total fee</span><strong>{formatMoney(totalFee)}</strong></div>
                    <div><span>Discount</span><strong className="discount-text">−{formatMoney(totalDiscount)}</strong></div>
                    <div className="grand-total"><span>Payable</span><strong>{formatMoney(totalPayable)}</strong></div>
                  </div>
                  <p className="summary-note">The course rows reconcile exactly to the total discount shown above.</p>
                </>
              )}
            </section>
          </div>
        </form>
      )}
    </div>
  );
}
