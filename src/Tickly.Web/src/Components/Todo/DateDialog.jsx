import { useState } from 'react';
import { errorMessage } from '../../api/client';
import { dueToPayload, initialDue, validateDue } from '../../utils';
import Modal from '../Modal';
import DueInput from './DueInput';

// Pick a due date: "in 3 hours" or an exact date. With optional=true the todo can keep its old date (reopen).
// onConfirm receives what the API takes: { dueOnUtc, dueInMinutes } with one of them set (or both null to keep).
export default function DateDialog({ title, confirmLabel, initial, optional = false, note, onConfirm, onClose }) {
  const [due, setDue] = useState(() => initialDue({ initial, allowKeep: optional }));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  const submit = async (e) => {
    e.preventDefault();
    // Checked against the clock at the moment of sending, not the moment the dialog opened.
    const message = validateDue(due, false);
    if (message) { setError(message); return; }
    setBusy(true); setError('');
    try { await onConfirm(dueToPayload(due)); }
    catch (err) { setError(errorMessage(err)); setBusy(false); }
  };

  return (
    <Modal title={title} onClose={onClose} narrow>
      <form className="stack" onSubmit={submit}>
        {note && <p className="muted">{note}</p>}
        <DueInput value={due} onChange={(next) => { setError(''); setDue(next); }} allowKeep={optional} error={error} />
        <div className="modal-actions">
          <button type="button" className="btn ghost" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn primary" disabled={busy}>{confirmLabel}</button>
        </div>
      </form>
    </Modal>
  );
}
