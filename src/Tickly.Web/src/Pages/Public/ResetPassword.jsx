import { useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { authApi } from '../../api';
import { errorMessage } from '../../api/client';
import PublicShell from './PublicShell';

export default function ResetPassword() {
  const { userId, tokenId } = useParams();
  const [form, setForm] = useState({ password: '', confirmPassword: '' });
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [done, setDone] = useState(false);
  const set = (k) => (e) => setForm((f) => ({ ...f, [k]: e.target.value }));

  const submit = async (e) => {
    e.preventDefault();
    setBusy(true); setError('');
    try { await authApi.resetPassword(userId, tokenId, form); setDone(true); }
    catch (err) { setError(errorMessage(err, 'This link is invalid or has expired.')); setBusy(false); }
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
        <label className="field"><span>Confirm password</span><input required type="password" autoComplete="new-password" value={form.confirmPassword} onChange={set('confirmPassword')} /></label>
        {error && <p className="form-error" role="alert">{error}</p>}
        <button type="submit" className="btn primary" disabled={busy}>Reset password</button>
      </form>
    </PublicShell>
  );
}
