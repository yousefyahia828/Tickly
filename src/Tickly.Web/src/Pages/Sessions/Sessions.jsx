import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { usersApi } from '../../api';
import { errorMessage } from '../../api/client';
import { notify } from '../../notify';
import { asUtc, timeAgo } from '../../utils';
import useNow from '../../hooks/useNow';
import Icon from '../../Components/Icon';
import Modal from '../../Components/Modal';
import DeviceIcon from '../../Components/Sessions/DeviceIcon';
import { parseDevice } from '../../deviceInfo';

const ACTIVE_NOW_MS = 5 * 60 * 1000;
const LEAVE_MS = 220;
const signedInAt = (value) => new Intl.DateTimeFormat(undefined, {
  month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit',
}).format(new Date(asUtc(value)));
const plural = (count, one, many) => `${count} ${count === 1 ? one : many}`;

function SessionCard({ session, now, current = false, busy = false, leaving = false, onSignOut }) {
  const { label } = parseDevice(session.deviceName);
  const live = now - new Date(asUtc(session.lastUsedOnUtc)).getTime() < ACTIVE_NOW_MS;
  return (
    <article className={`sx-card${current ? ' sx-current' : ''}${leaving ? ' leaving' : ''}`}>
      <div className="sx-top">
        <DeviceIcon name={session.deviceName} size={current ? 'lg' : 'md'} />
        <div className="sx-head">
          <h3 className="sx-name">{label}</h3>
          {current && <span className="chip sx-chip-current">This device</span>}
        </div>
      </div>
      <ul className="sx-meta">
        <li>
          {live
            ? <span className="sx-live"><i className="sx-dot" />Active now</span>
            : <><Icon name="clock" />Last active <strong>{timeAgo(session.lastUsedOnUtc)}</strong></>}
        </li>
        <li><Icon name="globe" />{session.ipAddress ? <strong>{session.ipAddress}</strong> : 'IP address unavailable'}</li>
        <li><Icon name="calendar" />Signed in <strong>{signedInAt(session.createdOnUtc)}</strong></li>
      </ul>
      {!current && (
        <button type="button" className="btn small sx-signout" disabled={busy} onClick={() => onSignOut(session)}>
          <Icon name="logout" /> {busy ? 'Signing out…' : 'Sign out'}
        </button>
      )}
    </article>
  );
}

function Skeleton() {
  return (
    <div className="sx-page" aria-hidden="true">
      <div className="panel sx-skel sx-skel-summary" />
      <div className="sx-grid">
        {[0, 1, 2].map((i) => <div className="sx-card sx-skel" key={i} />)}
      </div>
    </div>
  );
}

export default function Sessions() {
  const now = useNow();
  const [sessions, setSessions] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [busyId, setBusyId] = useState(null);
  const [leaving, setLeaving] = useState(() => new Set());
  const [confirmAll, setConfirmAll] = useState(false);
  const [revokingAll, setRevokingAll] = useState(false);

  // The first load starts with loading = true; "Try again" turns it back on before calling this.
  const load = useCallback(async ({ silent = false } = {}) => {
    try {
      setSessions(await usersApi.sessions());
      setError('');
    } catch (e) {
      if (!silent) setError(errorMessage(e));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    let alive = true;
    usersApi.sessions()
      .then((list) => { if (alive) setSessions(list); })
      .catch((e) => { if (alive) setError(errorMessage(e)); })
      .finally(() => { if (alive) setLoading(false); });
    return () => { alive = false; };
  }, []);

  // Coming back to the tab shows what changed while you were away.
  useEffect(() => {
    const onFocus = () => load({ silent: true });
    window.addEventListener('focus', onFocus);
    return () => window.removeEventListener('focus', onFocus);
  }, [load]);

  const retry = () => { setError(''); setLoading(true); load(); };

  const current = sessions.find((s) => s.isCurrent);
  const others = useMemo(() => sessions.filter((s) => !s.isCurrent), [sessions]);

  const signOut = async (session) => {
    setBusyId(session.id);
    try {
      await usersApi.revokeSession(session.id);
      notify.success(`${parseDevice(session.deviceName).label} was signed out.`);
      setLeaving((ids) => new Set(ids).add(session.id));
      setTimeout(() => setSessions((list) => list.filter((s) => s.id !== session.id)), LEAVE_MS);
    } catch (e) {
      if (e?.response?.status === 404) {
        notify.info('That device was already signed out.');
        load({ silent: true });
      } else {
        notify.error(e);
      }
    } finally {
      setBusyId(null);
    }
  };

  const signOutOthers = async () => {
    setRevokingAll(true);
    try {
      const result = await usersApi.revokeOtherSessions();
      const count = Number.isFinite(result?.count) ? result.count : others.length;
      notify.success(count === 0 ? 'No other devices were signed in.' : `Signed out ${plural(count, 'other device', 'other devices')}.`);
      setConfirmAll(false);
      await load({ silent: true });
    } catch (e) {
      notify.error(e);
    } finally {
      setRevokingAll(false);
    }
  };

  return (
    <>
      <Link to="/profile" className="sx-back"><Icon name="arrow" /> Profile</Link>
      <div className="page-head">
        <div>
          <p className="eyebrow">SECURITY</p>
          <h1>Devices &amp; sessions</h1>
          <p className="muted">Everywhere you’re signed in to Tickly. Sign out of anything you don’t use or recognise.</p>
        </div>
      </div>

      {error && <div className="form-error" role="alert">{error} <button className="link-btn" type="button" onClick={retry}>Try again</button></div>}

      {loading ? <Skeleton /> : !error && (
        <div className="sx-page">
          <section className="panel sx-summary">
            <span className="sx-shield"><Icon name="shield" /></span>
            <div>
              <strong>{plural(sessions.length, 'active session', 'active sessions')}</strong>
              <p className="muted">
                {others.length === 0
                  ? 'Only this device is signed in.'
                  : `${plural(others.length, 'other device is', 'other devices are')} signed in to your account.`}
              </p>
            </div>
            <div className="sx-actions">
              <button type="button" className="btn sx-signout" disabled={others.length === 0 || revokingAll} onClick={() => setConfirmAll(true)}>
                <Icon name="logout" /> Sign out all other devices
              </button>
            </div>
          </section>

          {current && (
            <section aria-label="This device">
              <SessionCard session={current} now={now} current />
            </section>
          )}

          <section aria-labelledby="sx-others-title">
            <div className="sx-section-head">
              <h2 id="sx-others-title">Other devices</h2>
              {others.length > 0 && <span className="chip">{others.length}</span>}
            </div>
            {others.length > 0 ? (
              <div className="sx-grid">
                {others.map((session) => (
                  <SessionCard key={session.id} session={session} now={now} busy={busyId === session.id}
                    leaving={leaving.has(session.id)} onSignOut={signOut} />
                ))}
              </div>
            ) : (
              <div className="panel sx-empty">
                <span className="sx-shield"><Icon name="check" /></span>
                <strong>No other devices</strong>
                <p className="muted">You’re only signed in here. Devices you sign in on will show up in this list.</p>
              </div>
            )}
          </section>

          <section className="panel sx-tip">
            <Icon name="alert" />
            <p className="muted">
              A device you sign out loses access within a few minutes. Don’t recognise one? Sign it out and{' '}
              <Link to="/profile" className="text-link">change your password</Link>.
            </p>
          </section>
        </div>
      )}

      {confirmAll && (
        <Modal title="Sign out other devices?" onClose={() => !revokingAll && setConfirmAll(false)} narrow>
          <p className="muted">
            {plural(others.length, 'other device', 'other devices')} will be signed out. You stay signed in here. They’ll need to sign in again and lose access within a few minutes.
          </p>
          <div className="modal-actions">
            <button type="button" className="btn ghost" onClick={() => setConfirmAll(false)} disabled={revokingAll}>Cancel</button>
            <button type="button" className="btn danger" onClick={signOutOthers} disabled={revokingAll}>{revokingAll ? 'Signing out…' : 'Sign out other devices'}</button>
          </div>
        </Modal>
      )}
    </>
  );
}
