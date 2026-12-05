import { useEffect, useState } from 'react';
import { toast } from 'react-toastify';
import { PRIORITY_OPTIONS, priorityToInt, todosApi } from '../../api';
import { errorMessage } from '../../api/client';
import useFormErrors from '../../hooks/useFormErrors';
import FormField from '../Form/FormField';
import { controlProps } from '../Form/controlProps';
import useNow from '../../hooks/useNow';
import { dueRuleMessage, fromLocalInput, localInputAt, minDueFromNowMs, toLocalInput } from '../../utils';
import Modal from '../Modal';
import Select from '../ui/Select';

const KNOWN_FIELDS = ['title', 'description', 'dueOnUtc'];

// Create (todo = null) or edit. When editing, only title and description change here:
// due date and priority decide the points, so they have their own actions.
export default function TodoModal({ todo, onClose, onSaved }) {
  const editing = Boolean(todo);
  const [form, setForm] = useState({ title: '', description: '', priority: 'Medium', due: toLocalInput(), isScored: true });
  const [loading, setLoading] = useState(editing);
  const [busy, setBusy] = useState(false);
  const { message: error, fields, apply, clear, clearField } = useFormErrors();
  const [loadError, setLoadError] = useState('');
  const [dueError, setDueError] = useState('');
  const now = useNow(); // the picker's `min` moves forward with the clock while the modal stays open

  useEffect(() => {
    if (!editing) return;
    todosApi.get(todo.id)
      .then((t) => setForm((f) => ({ ...f, title: t.title, description: t.description ?? '' })))
      .catch((e) => setLoadError(errorMessage(e)))
      .finally(() => setLoading(false));
  }, [editing, todo]);

  const set = (key, field = key) => (e) => {
    setForm((f) => ({ ...f, [key]: e.target.type === 'checkbox' ? e.target.checked : e.target.value }));
    clearField(field);
  };

  const submit = async (e) => {
    e.preventDefault();
    // Checked against the clock at the moment of sending, not the moment the modal opened.
    if (!editing && new Date(form.due).getTime() < Date.now() + minDueFromNowMs(form.isScored)) {
      setDueError(dueRuleMessage(form.isScored));
      return;
    }
    setBusy(true); clear(); setLoadError(''); setDueError('');
    try {
      const base = { title: form.title.trim(), description: form.description.trim() };
      if (editing) await todosApi.update(todo.id, base);
      else await todosApi.create({ ...base, priority: priorityToInt(form.priority), dueOnUtc: fromLocalInput(form.due), isScored: form.isScored });
      toast.success(editing ? 'Todo updated' : 'Todo created');
      onSaved();
    } catch (err) {
      apply(err, { knownFields: KNOWN_FIELDS });
      setBusy(false);
    }
  };

  return (
    <Modal title={editing ? 'Edit todo' : 'New todo'} onClose={onClose}>
      <form className="stack" onSubmit={submit}>
        <FormField id="title" label="Title" error={fields.title}>
          <input {...controlProps('title', fields.title)} autoFocus value={form.title} onChange={set('title')} disabled={loading} />
        </FormField>
        <FormField id="description" label="Description" error={fields.description}>
          <textarea {...controlProps('description', fields.description)} rows="3" value={form.description} onChange={set('description')} disabled={loading} />
        </FormField>
        {!editing && (
          <div className="field-row">
            <div className="field"><span>Priority</span>
              <Select label="Priority" value={form.priority} onChange={(v) => setForm((f) => ({ ...f, priority: v }))} options={PRIORITY_OPTIONS} />
            </div>
            <FormField id="due" label="Due" error={fields.dueOnUtc || dueError}
              hint={form.isScored ? 'Scored todos need at least 6 hours.' : 'At least 5 minutes from now.'}>
              <input {...controlProps('due', fields.dueOnUtc || dueError)} required type="datetime-local" value={form.due}
                min={localInputAt(minDueFromNowMs(form.isScored), now)}
                onChange={(e) => { setDueError(''); set('due', 'dueOnUtc')(e); }} />
            </FormField>
          </div>
        )}
        {!editing && (
          <label className="check-row"><input type="checkbox" checked={form.isScored} onChange={set('isScored')} />
            <span>Earn points for this todo</span></label>
        )}
        {(error || loadError) && <p className="form-error" role="alert">{error || loadError}</p>}
        <div className="modal-actions">
          <button type="button" className="btn ghost" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn primary" disabled={busy || loading}>{editing ? 'Save changes' : 'Create todo'}</button>
        </div>
      </form>
    </Modal>
  );
}
