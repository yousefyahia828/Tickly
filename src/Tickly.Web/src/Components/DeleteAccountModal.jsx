import { useState } from 'react';
import Modal from './Modal';
import Icon from './Icon';
import FormField from './Form/FormField';
import { controlProps } from './Form/controlProps';
import useFormErrors from '../hooks/useFormErrors';
import { useAuth } from '../context/AuthContext';

// Users.InvalidPassword comes back as 403 with no field, so pin it to the password input.
const DELETE_ERRORS = {
  knownFields: ['password'],
  codeFields: { 'Users.InvalidPassword': 'password' },
};

export default function DeleteAccountModal({ user, onClose }) {
  const { deleteAccount } = useAuth();
  const [password, setPassword] = useState('');
  const [understood, setUnderstood] = useState(false);
  const [busy, setBusy] = useState(false);
  const { message, fields, apply, clear, clearField } = useFormErrors();

  const close = () => { if (!busy) onClose(); };
  const canSubmit = understood && password.length > 0 && !busy;

  const submit = async (e) => {
    e.preventDefault();
    if (!canSubmit) return;
    setBusy(true); clear();
    try {
      // On success the session is dropped, the route guard sends the user home and this modal unmounts.
      await deleteAccount(password);
    } catch (err) {
      apply(err, DELETE_ERRORS);
      setBusy(false);
    }
  };

  return (
    <Modal title="Delete your account?" onClose={close} narrow>
      <form className="stack" onSubmit={submit} noValidate>
        <div className="danger-callout" role="alert">
          <Icon name="alert" />
          <div>
            <strong>This cannot be undone.</strong>
            <p>Deleting <strong>{user.email}</strong> permanently erases:</p>
            <ul>
              <li>All your todos</li>
              <li>Your points, level and score history</li>
              <li>Your notifications and active sessions</li>
            </ul>
          </div>
        </div>

        <FormField id="deletePassword" label="Confirm with your password" error={fields.password}>
          <input {...controlProps('deletePassword', fields.password)} type="password" autoComplete="current-password" autoFocus
            value={password} onChange={(e) => { setPassword(e.target.value); clearField('password'); }} />
        </FormField>

        <label className="check-row option-card">
          <input type="checkbox" checked={understood} onChange={(e) => setUnderstood(e.target.checked)} />
          <span><strong>I understand my data will be permanently lost</strong><small>There is no way to recover it afterwards.</small></span>
        </label>

        {message ? <p className="form-error" role="alert">{message}</p> : null}

        <div className="modal-actions">
          <button type="button" className="btn ghost" onClick={close} disabled={busy}>Cancel</button>
          <button type="submit" className="btn danger" disabled={!canSubmit}><Icon name="trash" />{busy ? 'Deleting...' : 'Delete my account'}</button>
        </div>
      </form>
    </Modal>
  );
}