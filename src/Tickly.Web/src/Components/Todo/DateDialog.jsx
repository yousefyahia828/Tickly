import { useState } from 'react';
import { errorMessage } from '../../api/client';
import { fromLocalInput, toLocalInput } from '../../utils';
import Modal from '../Modal';

// Pick a due date. With optional=true an empty date is allowed (reopen keeps the old one).
export default function DateDialog({ title, confirmLabel, initial, optional = false, note, onConfirm, onClose }) {
  const [value, setValue] = useState(optional ? '' : toLocalInput(initial));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  const submit = async (e) => {
    e.preventDefault();
    setBusy(true); setError('');
    try { await onConfirm(fromLocalInput(value)); }
    catch (err) { setError(errorMessage(err)); setBusy(false); }
  };

  return (
    <Modal title={title} onClose={onClose} narrow>
      <form className="stack" onSubmit={submit}>
        {note && <p className="muted">{note}</p>}
        <label className="field"><span>{optional ? 'New due date (optional)' : 'Due date'}</span>
          <input type="datetime-local" required={!optional} value={value} onChange={(e) => setValue(e.target.value)} /></label>
        {error && <p className="form-error" role="alert">{error}</p>}
        <div className="modal-actions">
          <button type="button" className="btn ghost" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn primary" disabled={busy}>{confirmLabel}</button>
        </div>
      </form>
    </Modal>
  );
}
