import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { toast } from 'react-toastify';
import { authApi } from '../../api';
import PasswordStrength from '../../Components/PasswordStrength';
import { errorMessage } from '../../api/client';
import PublicShell from './PublicShell';

export default function ResetPassword() {
  const { userId, tokenId } = useParams();
  const navigate = useNavigate();
  const [form, setForm] = useState({ password: '', confirmPassword: '' });
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [done, setDone] = useState(false);
  const set = (k) => (e) => setForm((f) => ({ ...f, [k]: e.target.value }));

  const submit = async (e) => {
    e.preventDefault();
    setBusy(true); setError('');
    try { await authApi.resetPassword(userId, tokenId, form); toast.success('Password changed'); setDone(true); }
    catch (err) {
      // 409 means the token can no longer be used: send the person to the invalid-link page.
      if (err?.response?.status === 409) { navigate('/invalid-link?type=password-reset', { replace: true }); return; }
      setError(errorMessage(err)); setBusy(false);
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
      <form className="stack" onSubmit={submit}>
        <label className="field"><span>New password</span><input required type="password" autoComplete="new-password" value={form.password} onChange={set('password')} /></label>
        <PasswordStrength value={form.password} />
        <label className="field"><span>Confirm password</span><input required type="password" autoComplete="new-password" value={form.confirmPassword} onChange={set('confirmPassword')} /></label>
        {error && <p className="form-error" role="alert">{error}</p>}
        <button type="submit" className="btn primary" disabled={busy}>Reset password</button>
      </form>
    </PublicShell>
  );
}
