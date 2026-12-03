import { useState } from 'react';
import { DEFAULT_FOCUS_MINUTES, FOCUS_MINUTES } from '../../api';
import { errorMessage } from '../../api/client';
import Modal from '../Modal';

// Pick how long to focus on one todo. The API refuses the start while another session or a break is running,
// and its message is shown here.
export default function FocusDialog({ todo, onStart, onClose }) {
  const [minutes, setMinutes] = useState(DEFAULT_FOCUS_MINUTES);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  const submit = async (e) => {
    e.preventDefault();
    setBusy(true); setError('');
    try { await onStart(minutes); }
    catch (err) { setError(errorMessage(err)); setBusy(false); }
  };

  return (
    <Modal title="Start focus session" onClose={onClose} narrow>
      <form className="stack" onSubmit={submit}>
        <p className="focus-dialog-todo">{todo.title}</p>
        <div className="field"><span>Focus time</span>
          <div className="seg" role="group" aria-label="Focus time">
            {FOCUS_MINUTES.map((m) => (
              <button key={m} type="button" className={m === minutes ? 'active' : ''} aria-pressed={m === minutes}
                onClick={() => setMinutes(m)}>{m} min</button>
            ))}
          </div>
        </div>
        <p className="muted">When the time is up you get a short break. You cannot start another session during the break.</p>
        {error && <p className="form-error" role="alert">{error}</p>}
        <div className="modal-actions">
          <button type="button" className="btn ghost" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn primary" disabled={busy}>Start focus</button>
        </div>
      </form>
    </Modal>
  );
}
