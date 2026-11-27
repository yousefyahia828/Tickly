import { useState } from 'react';
import { toast } from 'react-toastify';
import { LOGOUT_OTHER_SESSIONS_FIELD, authApi, usersApi } from '../../api';
import { errorMessage } from '../../api/client';
import { useAuth } from '../../context/AuthContext';
import Icon from '../../Components/Icon';
import PasswordStrength from '../../Components/PasswordStrength';

// Runs an action, toasts the success text and keeps the error inline next to the form.
function useAction() {
  const [state, setState] = useState({ busy: false, error: '' });
  const run = async (action, okText) => {
    setState({ busy: true, error: '' });
    try { await action(); toast.success(okText); setState({ busy: false, error: '' }); return true; }
    catch (e) { setState({ busy: false, error: errorMessage(e) }); return false; }
  };
  return [state, run];
}

function Feedback({ state }) {
  return state.error ? <p className="form-error" role="alert">{state.error}</p> : null;
}

function NameForm({ user, refreshUser }) {
  const [first, setFirst] = useState(user.firstName);
  const [last, setLast] = useState(user.lastName);
  const [state, run] = useAction();
  const submit = (e) => {
    e.preventDefault();
    run(async () => { await usersApi.changeName({ firstName: first.trim(), lastName: last.trim() }); await refreshUser(); }, 'Name updated.');
  };
  return (
    <form className="panel stack" onSubmit={submit}>
      <h2>Name</h2>
      <div className="field-row">
        <label className="field"><span>First name</span><input required value={first} onChange={(e) => setFirst(e.target.value)} /></label>
        <label className="field"><span>Last name</span><input required value={last} onChange={(e) => setLast(e.target.value)} /></label>
      </div>
      <Feedback state={state} />
      <div><button type="submit" className="btn primary" disabled={state.busy}>Save name</button></div>
    </form>
  );
}

function PasswordForm() {
  const empty = { currentPassword: '', newPassword: '', confirmNewPassword: '', logoutOthers: false };
  const [form, setForm] = useState(empty);
  const [state, run] = useAction();
  const set = (k) => (e) => setForm((f) => ({ ...f, [k]: e.target.type === 'checkbox' ? e.target.checked : e.target.value }));
  const submit = async (e) => {
    e.preventDefault();
    const { logoutOthers, ...fields } = form;
    const body = logoutOthers ? { ...fields, [LOGOUT_OTHER_SESSIONS_FIELD]: true } : fields;
    const message = logoutOthers ? 'Password changed. Other devices were signed out.' : 'Password changed.';
    if (await run(() => usersApi.changePassword(body), message)) setForm(empty);
  };
  return (
    <form className="panel stack" onSubmit={submit}>
      <h2>Password</h2>
      <label className="field"><span>Current password</span><input required type="password" autoComplete="current-password" value={form.currentPassword} onChange={set('currentPassword')} /></label>
      <div className="field-row">
        <label className="field"><span>New password</span><input required type="password" autoComplete="new-password" value={form.newPassword} onChange={set('newPassword')} /></label>
        <label className="field"><span>Confirm new password</span><input required type="password" autoComplete="new-password" value={form.confirmNewPassword} onChange={set('confirmNewPassword')} /></label>
      </div>
      <PasswordStrength value={form.newPassword} />
      <label className="check-row option-card">
        <input type="checkbox" checked={form.logoutOthers} onChange={set('logoutOthers')} />
        <span><strong>Sign out of all other devices</strong><small>Keeps you signed in here and ends your other sessions.</small></span>
      </label>
      <Feedback state={state} />
      <div><button type="submit" className="btn primary" disabled={state.busy}>Change password</button></div>
    </form>
  );
}

function EmailSection({ user, refreshUser }) {
  const [newEmail, setNewEmail] = useState('');
  const [state, run] = useAction();
  const [verify, runVerify] = useAction();

  const request = async (e) => {
    e.preventDefault();
    if (await run(async () => { await usersApi.requestEmailChange(newEmail.trim()); await refreshUser(); }, 'Check the new address for a confirmation link.')) setNewEmail('');
  };

  return (
    <section className="panel stack">
      <h2>Email</h2>
      <p>{user.email} <span className={`chip ${user.emailVerified ? 'status-completed' : 'status-overdue'}`}>{user.emailVerified ? 'Verified' : 'Not verified'}</span></p>
      {!user.emailVerified && (
        <div>
          <button type="button" className="btn small" disabled={verify.busy} onClick={() => runVerify(() => authApi.requestEmailVerification(), 'Verification email sent.')}>Send verification email</button>
          <Feedback state={verify} />
        </div>
      )}

      {user.pendingEmail ? (
        <div className="stack">
          <p className="muted">Waiting for you to confirm <strong>{user.pendingEmail}</strong>.</p>
          <div className="btn-row">
            <button type="button" className="btn small" disabled={state.busy} onClick={() => run(() => usersApi.requestEmailChangeVerification(), 'Confirmation email sent again.')}>Resend confirmation</button>
            <button type="button" className="btn small ghost" disabled={state.busy} onClick={() => run(async () => { await usersApi.cancelEmailChange(); await refreshUser(); }, 'Email change cancelled.')}>Cancel change</button>
          </div>
          <Feedback state={state} />
        </div>
      ) : (
        <form className="stack" onSubmit={request}>
          <label className="field"><span>New email</span><input required type="email" autoComplete="email" value={newEmail} onChange={(e) => setNewEmail(e.target.value)} /></label>
          <Feedback state={state} />
          <div><button type="submit" className="btn primary" disabled={state.busy}>Change email</button></div>
        </form>
      )}
    </section>
  );
}

export default function Profile() {
  const { user, refreshUser, logout } = useAuth();
  return (
    <>
      <div className="page-head">
        <h1>{user.fullName}</h1>
        <button type="button" className="btn ghost" onClick={logout}><Icon name="logout" /> Sign out</button>
      </div>
      <div className="sections">
        <NameForm user={user} refreshUser={refreshUser} />
        <EmailSection user={user} refreshUser={refreshUser} />
        <PasswordForm />
      </div>
    </>
  );
}
