import { useEffect, useState } from 'react';
import { toast } from 'react-toastify';
import { REVOKE_OTHER_SESSIONS_FIELD, authApi, usersApi } from '../../api';
import FormField from '../../Components/Form/FormField';
import { controlProps } from '../../Components/Form/controlProps';
import useFormErrors from '../../hooks/useFormErrors';
import { useAuth } from '../../context/AuthContext';
import useCooldown from '../../hooks/useCooldown';
import Icon from '../../Components/Icon';
import PasswordStrength from '../../Components/PasswordStrength';
import DeleteAccountModal from '../../Components/DeleteAccountModal';

// Runs an action, toasts the success text, and keeps the server's answer next to the form:
// per-input messages in `fields`, everything else in `message`.
function useAction(options) {
  const [busy, setBusy] = useState(false);
  const { message, fields, apply, clear, clearField } = useFormErrors();
  const run = async (action, okText) => {
    setBusy(true); clear();
    try { await action(); toast.success(okText); return true; }
    catch (e) { apply(e, options); return false; }
    finally { setBusy(false); }
  };
  return { busy, message, fields, clearField, clear, run };
}

function Feedback({ message }) {
  return message ? <p className="form-error" role="alert">{message}</p> : null;
}

const NAME_ERRORS = { knownFields: ['firstName', 'lastName'] };

function NameForm({ user, refreshUser }) {
  const [first, setFirst] = useState(user.firstName);
  const [last, setLast] = useState(user.lastName);
  const { busy, message, fields, clearField, run } = useAction(NAME_ERRORS);
  const submit = (e) => {
    e.preventDefault();
    run(async () => { await usersApi.changeName({ firstName: first.trim(), lastName: last.trim() }); await refreshUser(); }, 'Name updated.');
  };
  return (
    <form className="panel stack" onSubmit={submit} noValidate>
      <h2>Name</h2>
      <div className="field-row">
        <FormField id="firstName" label="First name" error={fields.firstName}>
          <input {...controlProps('firstName', fields.firstName)} value={first}
            onChange={(e) => { setFirst(e.target.value); clearField('firstName'); }} />
        </FormField>
        <FormField id="lastName" label="Last name" error={fields.lastName}>
          <input {...controlProps('lastName', fields.lastName)} value={last}
            onChange={(e) => { setLast(e.target.value); clearField('lastName'); }} />
        </FormField>
      </div>
      <Feedback message={message} />
      <div><button type="submit" className="btn primary" disabled={busy}>Save name</button></div>
    </form>
  );
}

// Users.InvalidPassword / Users.SamePassword are not validation errors, so the API sends no field: pin them to an input.
const PASSWORD_ERRORS = {
  knownFields: ['currentPassword', 'newPassword', 'confirmNewPassword'],
  codeFields: { 'Users.InvalidPassword': 'currentPassword', 'Users.SamePassword': 'newPassword' },
};

function PasswordForm({ user }) {
  const empty = { currentPassword: '', newPassword: '', confirmNewPassword: '', revokeOthers: false };
  const [form, setForm] = useState(empty);
  const { busy, message, fields, clearField, run } = useAction(PASSWORD_ERRORS);
  const set = (k) => (e) => {
    setForm((f) => ({ ...f, [k]: e.target.type === 'checkbox' ? e.target.checked : e.target.value }));
    clearField(k);
  };
  const submit = async (e) => {
    e.preventDefault();
    const { revokeOthers, ...passwords } = form;
    const body = revokeOthers ? { ...passwords, [REVOKE_OTHER_SESSIONS_FIELD]: true } : passwords;
    const okText = revokeOthers ? 'Password changed. Your other sessions were signed out.' : 'Password changed.';
    if (await run(() => usersApi.changePassword(body), okText)) setForm(empty);
  };
  return (
    <form className="panel stack" onSubmit={submit} noValidate>
      <h2>Password</h2>
      {/* Lets the browser tie the new password to this account and offer to update the saved one. */}
      <input type="text" name="username" autoComplete="username" value={user.email} readOnly tabIndex={-1} aria-hidden="true"
        style={{ position: 'absolute', width: 1, height: 1, opacity: 0, pointerEvents: 'none' }} />
      <FormField id="currentPassword" label="Current password" error={fields.currentPassword}>
        <input {...controlProps('currentPassword', fields.currentPassword)} type="password" autoComplete="current-password"
          value={form.currentPassword} onChange={set('currentPassword')} />
      </FormField>
      <div className="field-row">
        <FormField id="newPassword" label="New password" error={fields.newPassword}>
          <input {...controlProps('newPassword', fields.newPassword)} type="password" autoComplete="new-password"
            value={form.newPassword} onChange={set('newPassword')} />
        </FormField>
        <FormField id="confirmNewPassword" label="Confirm new password" error={fields.confirmNewPassword}>
          <input {...controlProps('confirmNewPassword', fields.confirmNewPassword)} type="password" autoComplete="new-password"
            value={form.confirmNewPassword} onChange={set('confirmNewPassword')} />
        </FormField>
      </div>
      <PasswordStrength value={form.newPassword} />
      <label className="check-row option-card">
        <input type="checkbox" checked={form.revokeOthers} onChange={set('revokeOthers')} />
        <span><strong>Sign out of my other sessions</strong><small>You stay signed in here. Every other place you are signed in will need to sign in again.</small></span>
      </label>
      <Feedback message={message} />
      <div><button type="submit" className="btn primary" disabled={busy}>Change password</button></div>
    </form>
  );
}

const EMAIL_ERRORS = {
  knownFields: ['newEmail'],
  codeFields: { 'Users.EmailNotUnique': 'newEmail', 'Users.SameEmail': 'newEmail' },
};

function EmailSection({ user, refreshUser }) {
  const [newEmail, setNewEmail] = useState('');
  const change = useAction(EMAIL_ERRORS);
  const verify = useAction();
  const verifyCooldown = useCooldown(`verify-email:${user.email.toLowerCase()}`, 60);
  const pendingCooldown = useCooldown(`pending-email:${user.email.toLowerCase()}`, 60);

  // The 403 shown here came from acting while the email was unverified; once the SignalR
  // 'email.verified' message flips the flag, those leftover errors no longer apply.
  const { clear: clearChange } = change;
  const { clear: clearVerify } = verify;
  useEffect(() => {
    if (user.emailVerified) { clearChange(); clearVerify(); }
  }, [user.emailVerified, clearChange, clearVerify]);

  const request = async (e) => {
    e.preventDefault();
    if (await change.run(async () => { await usersApi.requestEmailChange(newEmail.trim()); await refreshUser(); }, 'Check the new address for a confirmation link (and its Spam folder if it doesn’t show up).')) {
      setNewEmail('');
      pendingCooldown.start(); // an email just went out, so "Resend confirmation" starts on cooldown
    }
  };

  return (
    <section className="panel stack">
      <h2>Email</h2>
      <p>{user.email} <span className={`chip ${user.emailVerified ? 'status-completed' : 'status-overdue'}`}>{user.emailVerified ? 'Verified' : 'Not verified'}</span></p>
      {!user.emailVerified && (
        <div>
          <button type="button" className="btn small" disabled={verify.busy || verifyCooldown.active}
            onClick={async () => { if (await verify.run(() => authApi.requestEmailVerification(), 'Verification email sent. Check your inbox, or your Spam folder if you can’t find it.')) verifyCooldown.start(); }}>
            {verifyCooldown.active ? `Resend in ${verifyCooldown.left}s` : 'Send verification email'}
          </button>
          <Feedback message={verify.message} />
        </div>
      )}

      {user.pendingEmail ? (
        <div className="stack">
          <p className="muted">Waiting for you to confirm <strong>{user.pendingEmail}</strong>.</p>
          <div className="btn-row">
            <button type="button" className="btn small" disabled={change.busy || pendingCooldown.active}
              onClick={async () => { if (await change.run(() => usersApi.requestEmailChangeVerification(), 'Confirmation email sent again. Check your inbox or Spam folder.')) pendingCooldown.start(); }}>
              {pendingCooldown.active ? `Resend in ${pendingCooldown.left}s` : 'Resend confirmation'}
            </button>
            <button type="button" className="btn small ghost" disabled={change.busy} onClick={() => change.run(async () => { await usersApi.cancelEmailChange(); await refreshUser(); }, 'Email change cancelled.')}>Cancel change</button>
          </div>
          <Feedback message={change.message} />
        </div>
      ) : (
        <form className="stack" onSubmit={request} noValidate>
          <FormField id="newEmail" label="New email" error={change.fields.newEmail}>
            <input {...controlProps('newEmail', change.fields.newEmail)} type="email" autoComplete="email" value={newEmail}
              onChange={(e) => { setNewEmail(e.target.value); change.clearField('newEmail'); }} />
          </FormField>
          <Feedback message={change.message} />
          <div><button type="submit" className="btn primary" disabled={change.busy}>Change email</button></div>
        </form>
      )}
    </section>
  );
}

function DangerZone({ onDelete }) {
  return (
    <section className="panel stack danger-zone">
      <h2>Danger zone</h2>
      <div className="danger-zone-row">
        <div>
          <strong>Delete account</strong>
          <p className="muted">Permanently delete your account together with all your todos, points and history. This cannot be undone.</p>
        </div>
        <button type="button" className="btn danger" onClick={onDelete}><Icon name="trash" /> Delete account</button>
      </div>
    </section>
  );
}

export default function Profile() {
  const { user, refreshUser, logout } = useAuth();
  const [deleting, setDeleting] = useState(false);
  return (
    <>
      <div className="page-head">
        <h1>{user.fullName}</h1>
        <button type="button" className="btn ghost" onClick={logout}><Icon name="logout" /> Sign out</button>
      </div>
      <div className="sections">
        <NameForm user={user} refreshUser={refreshUser} />
        <EmailSection user={user} refreshUser={refreshUser} />
        <PasswordForm user={user} />
        <DangerZone onDelete={() => setDeleting(true)} />
      </div>
      {deleting && <DeleteAccountModal user={user} onClose={() => setDeleting(false)} />}
    </>
  );
}
