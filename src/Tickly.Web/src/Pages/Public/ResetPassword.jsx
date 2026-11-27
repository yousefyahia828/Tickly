import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { toast } from 'react-toastify';
import { authApi } from '../../api';
import FormField from '../../Components/Form/FormField';
import { controlProps } from '../../Components/Form/controlProps';
import PasswordStrength from '../../Components/PasswordStrength';
import useFormErrors from '../../hooks/useFormErrors';
import PublicShell from './PublicShell';

const KNOWN_FIELDS = ['password', 'confirmPassword'];

export default function ResetPassword() {
  const { userId, tokenId } = useParams();
  const navigate = useNavigate();
  const [form, setForm] = useState({ password: '', confirmPassword: '' });
  const [busy, setBusy] = useState(false);
  const { message: error, fields, apply, clear, clearField } = useFormErrors();
  const [done, setDone] = useState(false);
  const set = (k) => (e) => { setForm((f) => ({ ...f, [k]: e.target.value })); clearField(k); };

  const submit = async (e) => {
    e.preventDefault();
    setBusy(true); clear();
    try { await authApi.resetPassword(userId, tokenId, form); toast.success('Password changed'); setDone(true); }
    catch (err) {
      // 409 means the token can no longer be used: send the person to the invalid-link page.
      if (err?.response?.status === 409) { navigate('/invalid-link?type=password-reset', { replace: true }); return; }
      apply(err, { knownFields: KNOWN_FIELDS }); setBusy(false);
    }
  };

  if (done) {
    return (
      <PublicShell title="Password changed">
        <p className="form-notice">You can now sign in with your new password.</p>
        <Link className="btn primary" to="/">Go to sign in</Link>
      </PublicShell>
    );
  }
  return (
    <PublicShell title="Choose a new password">
      <form className="stack" onSubmit={submit} noValidate>
        <FormField id="password" label="New password" error={fields.password}>
          <input {...controlProps('password', fields.password)} type="password" autoComplete="new-password" value={form.password} onChange={set('password')} />
        </FormField>
        <PasswordStrength value={form.password} />
        <FormField id="confirmPassword" label="Confirm password" error={fields.confirmPassword}>
          <input {...controlProps('confirmPassword', fields.confirmPassword)} type="password" autoComplete="new-password" value={form.confirmPassword} onChange={set('confirmPassword')} />
        </FormField>
        {error && <p className="form-error" role="alert">{error}</p>}
        <button type="submit" className="btn primary" disabled={busy}>Reset password</button>
      </form>
    </PublicShell>
  );
}
