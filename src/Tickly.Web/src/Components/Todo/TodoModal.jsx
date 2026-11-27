import { useEffect, useState } from 'react';
import { toast } from 'react-toastify';
import { PRIORITIES, priorityToInt, todosApi } from '../../api';
import { errorMessage } from '../../api/client';
import { fromLocalInput, toLocalInput } from '../../utils';
import Modal from '../Modal';
import Select from '../ui/Select';

// Create (todo = null) or edit. Due date is changed through the separate reschedule action.
export default function TodoModal({ todo, onClose, onSaved }) {
  const editing = Boolean(todo);
  const [form, setForm] = useState({ title: '', description: '', priority: 'Medium', due: toLocalInput(), isScored: true });
  const [loading, setLoading] = useState(editing);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!editing) return;
    todosApi.get(todo.id)
      .then((t) => setForm((f) => ({ ...f, title: t.title, description: t.description ?? '', priority: t.priority })))
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  }, [editing, todo]);

  const set = (key) => (e) => setForm((f) => ({ ...f, [key]: e.target.type === 'checkbox' ? e.target.checked : e.target.value }));

  const submit = async (e) => {
    e.preventDefault();
    setBusy(true); setError('');
    try {
      const base = { title: form.title.trim(), description: form.description.trim(), priority: priorityToInt(form.priority) };
      if (editing) await todosApi.update(todo.id, base);
      else await todosApi.create({ ...base, dueOnUtc: fromLocalInput(form.due), isScored: form.isScored });
      toast.success(editing ? 'Todo updated' : 'Todo created');
      onSaved();
    } catch (err) {
      setError(errorMessage(err));
      setBusy(false);
    }
  };

  return (
    <Modal title={editing ? 'Edit todo' : 'New todo'} onClose={onClose}>
      <form className="stack" onSubmit={submit}>
        <label className="field"><span>Title</span>
          <input required autoFocus value={form.title} onChange={set('title')} disabled={loading} /></label>
        <label className="field"><span>Description</span>
          <textarea rows="3" value={form.description} onChange={set('description')} disabled={loading} /></label>
        <div className="field-row">
          <div className="field"><span>Priority</span>
            <Select label="Priority" value={form.priority} onChange={(v) => setForm((f) => ({ ...f, priority: v }))}
              options={[{ value: 'Low', label: 'Low', tone: 'green' }, { value: 'Medium', label: 'Medium', tone: 'amber' }, { value: 'High', label: 'High', tone: 'red' }]} />
          </div>
          {!editing && (
            <label className="field"><span>Due</span>
              <input required type="datetime-local" value={form.due} onChange={set('due')} /></label>
          )}
        </div>
        {!editing && (
          <label className="check-row"><input type="checkbox" checked={form.isScored} onChange={set('isScored')} />
            <span>Earn points for this todo</span></label>
        )}
        {error && <p className="form-error" role="alert">{error}</p>}
        <div className="modal-actions">
          <button type="button" className="btn ghost" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn primary" disabled={busy || loading}>{editing ? 'Save changes' : 'Create todo'}</button>
        </div>
      </form>
    </Modal>
  );
}
