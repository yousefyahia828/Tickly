import { useEffect, useRef, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { authApi, usersApi } from '../../api';
import { errorMessage } from '../../api/client';
import { tokenStore } from '../../api/client';
import { useAuth } from '../../context/AuthContext';
import PublicShell from './PublicShell';

// Landing page for links in emails: runs the GET once and shows the result.
function LinkResult({ title, run, success, afterSuccess }) {
  const { userId, tokenId } = useParams();
  const [state, setState] = useState({ status: 'loading', message: '' });
  const ran = useRef(false);

  useEffect(() => {
    if (ran.current) return; // tokens are single-use: never call twice (StrictMode)
    ran.current = true;
    run(userId, tokenId)
      .then(() => { setState({ status: 'ok', message: success }); afterSuccess?.(); })
      .catch((e) => setState({ status: 'error', message: errorMessage(e, 'This link is invalid or has expired.') }));
  }, [userId, tokenId, run, success, afterSuccess]);

  return (
    <PublicShell title={title}>
      {state.status === 'loading' && <p className="muted">Checking your link…</p>}
      {state.status === 'ok' && <p className="form-notice">{state.message}</p>}
      {state.status === 'error' && <p className="form-error" role="alert">{state.message}</p>}
      {state.status !== 'loading' && <Link className="btn primary" to={tokenStore.get() ? '/dashboard' : '/'}>{tokenStore.get() ? 'Go to dashboard' : 'Go to sign in'}</Link>}
    </PublicShell>
  );
}

export function VerifyEmail() {
  const { refreshUser, user } = useAuth();
  return <LinkResult title="Verify email" run={authApi.verifyEmail} success="Your email is verified."
    afterSuccess={user ? () => refreshUser().catch(() => {}) : undefined} />;
}

export function VerifyEmailChange() {
  const { refreshUser, user } = useAuth();
  return <LinkResult title="Confirm new email" run={usersApi.verifyEmailChange} success="Your email address was changed."
    afterSuccess={user ? () => refreshUser().catch(() => {}) : undefined} />;
}
