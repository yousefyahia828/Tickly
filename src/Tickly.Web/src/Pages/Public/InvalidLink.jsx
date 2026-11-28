import { useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { toast } from 'react-toastify';
import { authApi } from '../../api';
import { errorMessage } from '../../api/client';
import { useAuth } from '../../context/AuthContext';
import Icon from '../../Components/Icon';
import useCooldown from '../../hooks/useCooldown';
import PublicShell from './PublicShell';

const CONTENT = {
  'email-verification': {
    title: 'Verification link expired',
    text: 'This email verification link is invalid or has expired. Request a new one and open it within its time limit.',
  },
  'password-reset': {
    title: 'Reset link expired',
    text: 'This password reset link is invalid or has expired. Request a new reset link to choose a new password.',
  },
};
const GENERIC = { title: 'Link not valid', text: 'This link is invalid or has expired.' };

function ResendVerification({ email }) {
  const cooldown = useCooldown(`verify-email:${email.toLowerCase()}`, 60);
  const [state, setState] = useState({ busy: false, sent: false, error: '' });
  const send = async () => {
    setState({ busy: true, sent: false, error: '' });
    try { await authApi.requestEmailVerification(); toast.success('Verification email sent'); setState({ busy: false, sent: true, error: '' }); cooldown.start(); }
    catch (e) { setState({ busy: false, sent: false, error: errorMessage(e) }); }
  };
  return (
    <>
      {state.sent && <p className="form-notice" role="status">A new verification email is on its way. Check your Spam folder if you can’t find it.</p>}
      {state.error && <p className="form-error" role="alert">{state.error}</p>}
      <button type="button" className="btn primary" onClick={send} disabled={state.busy || cooldown.active}>
        {cooldown.active ? `Resend in ${cooldown.left}s` : 'Send a new verification email'}
      </button>
    </>
  );
}

// Landing page for expired or invalid email links: /invalid-link?type=email-verification | password-reset
export default function InvalidLink() {
  const [sp] = useSearchParams();
  const type = sp.get('type');
  const { title, text } = CONTENT[type] ?? GENERIC;
  const { user, ready } = useAuth();

  return (
    <PublicShell title={title}>
      <span className="status-icon" aria-hidden="true"><Icon name="alert" /></span>
      <p className="muted">{text}</p>

      {ready && type === 'email-verification' && (user ? (
        <>
          <ResendVerification email={user.email} />
          <Link className="text-link" to="/dashboard">Go to dashboard</Link>
        </>
      ) : (
        <>
          <p className="muted">Sign in to request a new verification email.</p>
          <Link className="btn primary" to="/">Go to sign in</Link>
        </>
      ))}

      {type === 'password-reset' && (
        <>
          <Link className="btn primary" to="/?view=forgot">Request a new reset link</Link>
          <Link className="text-link" to="/">Back to sign in</Link>
        </>
      )}

      {!CONTENT[type] && <Link className="btn primary" to="/">Go to home</Link>}
    </PublicShell>
  );
}
