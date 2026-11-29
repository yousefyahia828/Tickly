import { useState } from 'react';
import { PRIORITY_OPTIONS } from '../../api';
import { errorMessage } from '../../api/client';
import Modal from '../Modal';
import Select from '../ui/Select';

// Change the priority of an existing todo. A scored todo that is still active is locked by the API,
// and the row does not offer this action for it, so a scored todo here has already earned its points.
export default function PriorityDialog({ todo, onConfirm, onClose }) {
  const [value, setValue] = useState(todo.priority);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  const submit = async (e) => {
    e.preventDefault();
    setBusy(true); setError('');
    try { await onConfirm(value); }
    catch (err) { setError(errorMessage(err)); setBusy(false); }
  };

  return (
    <Modal title="Change priority" onClose={onClose} narrow>
      <form className="stack" onSubmit={submit}>
        {todo.isScored !== false && (
          <p className="muted">This todo already earned its points. Changing the priority does not change them.</p>
        )}
        <div className="field"><span>Priority</span>
          <Select label="Priority" value={value} onChange={setValue} options={PRIORITY_OPTIONS} />
        </div>
        {error && <p className="form-error" role="alert">{error}</p>}
        <div className="modal-actions">
          <button type="button" className="btn ghost" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn primary" disabled={busy || value === todo.priority}>Save priority</button>
        </div>
      </form>
    </Modal>
  );
}
