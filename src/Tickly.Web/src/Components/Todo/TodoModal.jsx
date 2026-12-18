import { useEffect, useState } from 'react';
import { toast } from 'react-toastify';
import { PRIORITY_OPTIONS, priorityToInt, todosApi } from '../../api';
import { errorMessage } from '../../api/client';
import useFormErrors from '../../hooks/useFormErrors';
import AutoTextarea from '../Form/AutoTextarea';
import FormField from '../Form/FormField';
import { controlProps } from '../Form/controlProps';
import { dueToPayload, initialDue, validateDue } from '../../utils';
import Modal from '../Modal';
import Select from '../ui/Select';
import DueInput from './DueInput';

const KNOWN_FIELDS = ['title', 'description', 'dueOnUtc', 'dueInMinutes'];
const DESCRIPTION_MAX = 200; // the API's limit

// Create (todo = null) or edit. When editing, only title and description change here:
// due date and priority decide the points, so they have their own actions.
export default function TodoModal({ todo, onClose, onSaved }) {
  const editing = Boolean(todo);
  const [form, setForm] = useState({ title: '', description: '', priority: 'Medium', isScored: true });
  const [due, setDue] = useState(() => initialDue());
  const [loading, setLoading] = useState(editing);
  const [busy, setBusy] = useState(false);
  const { message: error, fields, apply, clear, clearField } = useFormErrors();
  const [loadError, setLoadError] = useState('');
  const [dueError, setDueError] = useState('');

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
    const dueMessage = editing ? '' : validateDue(due, form.isScored);
    if (dueMessage) { setDueError(dueMessage); return; }
    setBusy(true); clear(); setLoadError(''); setDueError('');
    try {
      const base = { title: form.title.trim(), description: form.description.trim() };
      if (editing) await todosApi.update(todo.id, base);
      else await todosApi.create({ ...base, priority: priorityToInt(form.priority), ...dueToPayload(due), isScored: form.isScored });
      toast.success(editing ? 'Todo updated' : 'Todo created');
      onSaved();
    } catch (err) {
      apply(err, { knownFields: KNOWN_FIELDS });
      setBusy(false);
    }
  };

  return (
    <Modal title={editing ? 'Edit todo' : 'New todo'} onClose={onClose} wide={!editing}>
      {/* Creating: two columns on a wide screen (text on the left, scoring and due date on the right) so it stays short. */}
      <form className={`todo-form${editing ? '' : ' is-split'}`} onSubmit={submit}>
        <div className="todo-form-col">
          <FormField id="title" label="Title" error={fields.title}>
            <input {...controlProps('title', fields.title)} autoFocus value={form.title} onChange={set('title')} disabled={loading} />
          </FormField>
          <FormField id="description" label="Description" error={fields.description} aside={`${form.description.length}/${DESCRIPTION_MAX}`}>
            <AutoTextarea {...controlProps('description', fields.description)} minRows={3} maxRows={6} maxLength={DESCRIPTION_MAX}
              value={form.description} onChange={set('description')} disabled={loading} />
          </FormField>
          {!editing && (
            <div className="field"><span>Priority</span>
              <Select label="Priority" value={form.priority} onChange={(v) => setForm((f) => ({ ...f, priority: v }))} options={PRIORITY_OPTIONS} />
            </div>
          )}
        </div>
        {!editing && (
          <div className="todo-form-col">
            <label className={`check-card${form.isScored ? ' is-on' : ''}`}>
              <input type="checkbox" checked={form.isScored} onChange={set('isScored')} />
              <span className="check-card-text"><strong>Earn points</strong><small>{form.isScored ? 'Due at least 6 h from now' : 'No points for this todo'}</small></span>
            </label>
            <DueInput value={due} scored={form.isScored} error={fields.dueOnUtc || fields.dueInMinutes || dueError}
              onChange={(next) => { setDueError(''); clearField('dueOnUtc'); clearField('dueInMinutes'); setDue(next); }} />
          </div>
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
