export default function AlertMessage({ message, type = 'danger', onClose }) {
  if (!message) return null;

  return (
    <div className={`alert alert-${type} alert-dismissible fade show mb-3`} role="alert">
      {message}
      {onClose && (
        <button type="button" className="btn-close" aria-label="Dismiss" onClick={onClose} />
      )}
    </div>
  );
}
