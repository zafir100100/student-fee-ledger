import { useEffect, useState } from 'react';
import { get, patch, post } from '../api';
import { formatMoney } from '../format';
import AlertMessage from '../components/AlertMessage';
import LoadingState from '../components/LoadingState';

const emptyCourse = () => ({ name: '', feeAmount: '' });

export default function SetupPage({ branches, onBranchCreated, onNotice }) {
  const [branchName, setBranchName] = useState('');
  const [programName, setProgramName] = useState('');
  const [description, setDescription] = useState('');
  const [courses, setCourses] = useState([emptyCourse()]);
  const [programs, setPrograms] = useState([]);
  const [courseFees, setCourseFees] = useState({});
  const [savingBranch, setSavingBranch] = useState(false);
  const [savingProgram, setSavingProgram] = useState(false);
  const [loadingPrograms, setLoadingPrograms] = useState(true);
  const [updatingCourseId, setUpdatingCourseId] = useState(null);
  const [error, setError] = useState('');

  const loadPrograms = async () => {
    setLoadingPrograms(true);
    try {
      const result = await get('/programs');
      setPrograms(result);
      setCourseFees(Object.fromEntries(result.flatMap((program) =>
        program.courses.map((course) => [course.id, String(course.feeAmount)]))));
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      setLoadingPrograms(false);
    }
  };

  useEffect(() => {
    loadPrograms();
  }, []);

  const createBranch = async (event) => {
    event.preventDefault();
    setSavingBranch(true);
    setError('');
    try {
      const created = await post('/branches', { name: branchName });
      setBranchName('');
      await onBranchCreated(created.id);
      onNotice(`Branch “${created.name}” was created.`);
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      setSavingBranch(false);
    }
  };

  const updateCourse = (index, key, value) => {
    setCourses((current) => current.map((course, courseIndex) =>
      courseIndex === index ? { ...course, [key]: value } : course));
  };

  const createProgram = async (event) => {
    event.preventDefault();
    setSavingProgram(true);
    setError('');
    try {
      await post('/programs', {
        name: programName,
        description,
        courses: courses.map((course) => ({
          name: course.name,
          feeAmount: Number(course.feeAmount),
        })),
      });
      setProgramName('');
      setDescription('');
      setCourses([emptyCourse()]);
      await loadPrograms();
      onNotice('Program and courses were created.');
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      setSavingProgram(false);
    }
  };

  const saveCourseFee = async (courseId) => {
    setUpdatingCourseId(courseId);
    setError('');
    try {
      await patch(`/courses/${courseId}`, { feeAmount: Number(courseFees[courseId]) });
      await loadPrograms();
      onNotice('Course fee was updated. Existing student ledgers were not changed.');
    } catch (requestError) {
      setError(requestError.message);
    } finally {
      setUpdatingCourseId(null);
    }
  };

  return (
    <div className="page-stack">
      <div>
        <p className="eyebrow">ADMINISTRATION</p>
        <h1 className="page-title">Setup</h1>
        <p className="page-subtitle">Create branches, configure programs, and maintain current course fees.</p>
      </div>

      <AlertMessage message={error} onClose={() => setError('')} />

      <div className="row g-4">
        <div className="col-12 col-xl-5">
          <section className="surface-card h-100">
            <div className="section-heading">
              <div>
                <h2>Branches</h2>
                <p>Each branch receives a permanent three-digit receipt prefix.</p>
              </div>
            </div>
            <form onSubmit={createBranch} className="form-grid">
              <div>
                <label className="form-label" htmlFor="branchName">Branch name</label>
                <input
                  id="branchName"
                  className="form-control"
                  value={branchName}
                  onChange={(event) => setBranchName(event.target.value)}
                  maxLength={120}
                  placeholder="e.g. Dhanmondi Branch"
                  required
                />
              </div>
              <button className="btn btn-primary" type="submit" disabled={savingBranch}>
                {savingBranch ? 'Creating...' : 'Create branch'}
              </button>
            </form>

            <div className="list-divider" />
            <h3 className="small-heading">Existing branches</h3>
            {branches.length === 0 ? (
              <p className="empty-copy">No branches have been created yet.</p>
            ) : (
              <div className="simple-list">
                {branches.map((branch) => (
                  <div className="simple-list-row" key={branch.id}>
                    <span>{branch.name}</span>
                    <span className="code-label">{branch.branchCode}</span>
                  </div>
                ))}
              </div>
            )}
          </section>
        </div>

        <div className="col-12 col-xl-7">
          <section className="surface-card">
            <div className="section-heading">
              <div>
                <h2>New program</h2>
                <p>Add at least one course with its current whole-taka fee.</p>
              </div>
            </div>
            <form onSubmit={createProgram} className="form-grid">
              <div>
                <label className="form-label" htmlFor="programName">Program name</label>
                <input
                  id="programName"
                  className="form-control"
                  value={programName}
                  onChange={(event) => setProgramName(event.target.value)}
                  maxLength={180}
                  placeholder="e.g. Web Development - Spring 2027 Batch"
                  required
                />
              </div>
              <div>
                <label className="form-label" htmlFor="programDescription">Description <span className="optional-label">Optional</span></label>
                <textarea
                  id="programDescription"
                  className="form-control"
                  rows="2"
                  value={description}
                  onChange={(event) => setDescription(event.target.value)}
                  maxLength={1000}
                  placeholder="Short program details"
                />
              </div>
              <div className="section-subhead">
                <h3 className="small-heading mb-0">Courses and fees</h3>
                <button
                  type="button"
                  className="btn btn-sm btn-outline-secondary"
                  onClick={() => setCourses((current) => [...current, emptyCourse()])}
                >
                  Add course
                </button>
              </div>
              {courses.map((course, index) => (
                <div className="course-input-row" key={index}>
                  <div>
                    <label className="form-label" htmlFor={`courseName-${index}`}>Course name</label>
                    <input
                      id={`courseName-${index}`}
                      className="form-control"
                      value={course.name}
                      onChange={(event) => updateCourse(index, 'name', event.target.value)}
                      maxLength={180}
                      placeholder="e.g. Frontend Development"
                      required
                    />
                  </div>
                  <div>
                    <label className="form-label" htmlFor={`courseFee-${index}`}>Fee (BDT)</label>
                    <input
                      id={`courseFee-${index}`}
                      className="form-control"
                      type="number"
                      min="1"
                      step="1"
                      value={course.feeAmount}
                      onChange={(event) => updateCourse(index, 'feeAmount', event.target.value)}
                      placeholder="25000"
                      required
                    />
                  </div>
                  <button
                    type="button"
                    className="btn btn-sm btn-light remove-course"
                    onClick={() => setCourses((current) => current.filter((_, courseIndex) => courseIndex !== index))}
                    disabled={courses.length === 1}
                    aria-label={`Remove course ${index + 1}`}
                  >
                    Remove
                  </button>
                </div>
              ))}
              <button className="btn btn-primary align-self-start" type="submit" disabled={savingProgram}>
                {savingProgram ? 'Saving...' : 'Create program'}
              </button>
            </form>
          </section>
        </div>
      </div>

      <section className="surface-card">
        <div className="section-heading">
          <div>
            <h2>Programs and current course fees</h2>
            <p>Fee changes apply only to future admissions. Existing student fee snapshots remain unchanged.</p>
          </div>
        </div>
        {loadingPrograms ? <LoadingState label="Loading programs..." /> : programs.length === 0 ? (
          <p className="empty-copy">No programs have been created yet.</p>
        ) : (
          <div className="program-list">
            {programs.map((program) => (
              <article className="program-card" key={program.id}>
                <div className="program-card-heading">
                  <div>
                    <h3>{program.name}</h3>
                    {program.description && <p>{program.description}</p>}
                  </div>
                  <span className="count-label">{program.courses.length} courses</span>
                </div>
                <div className="table-responsive">
                  <table className="table align-middle mb-0">
                    <thead>
                      <tr><th>Course</th><th>Current fee</th><th className="text-end">Action</th></tr>
                    </thead>
                    <tbody>
                      {program.courses.map((course) => (
                        <tr key={course.id}>
                          <td>{course.name}</td>
                          <td>
                            <div className="fee-edit-field">
                              <span>৳</span>
                              <input
                                aria-label={`${course.name} fee`}
                                className="form-control form-control-sm"
                                type="number"
                                min="1"
                                step="1"
                                value={courseFees[course.id] ?? course.feeAmount}
                                onChange={(event) => setCourseFees((current) => ({
                                  ...current,
                                  [course.id]: event.target.value,
                                }))}
                              />
                              <span className="current-fee-hint">Now {formatMoney(course.feeAmount)}</span>
                            </div>
                          </td>
                          <td className="text-end">
                            <button
                              type="button"
                              className="btn btn-sm btn-outline-primary"
                              onClick={() => saveCourseFee(course.id)}
                              disabled={updatingCourseId === course.id
                                || Number(courseFees[course.id]) === course.feeAmount
                                || !Number.isInteger(Number(courseFees[course.id]))
                                || Number(courseFees[course.id]) <= 0}
                            >
                              {updatingCourseId === course.id ? 'Saving...' : 'Update fee'}
                            </button>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </article>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
