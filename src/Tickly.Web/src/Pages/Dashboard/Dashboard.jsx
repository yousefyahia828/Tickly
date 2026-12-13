import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { toast } from 'react-toastify';
import { authApi, todosApi } from '../../api';
import { errorMessage } from '../../api/client';
import { notify } from '../../notify';
import { useAuth } from '../../context/AuthContext';
import useCooldown from '../../hooks/useCooldown';
import { useAppData } from '../../context/AppDataContext';
import CountUp from '../../Components/CountUp';
import Icon from '../../Components/Icon';
import TodoRow from '../../Components/Todo/TodoRow';
import { usePomodoro } from '../../context/PomodoroContext';
import TodoModal from '../../Components/Todo/TodoModal';
import DateDialog from '../../Components/Todo/DateDialog';

// Every list tile also has sample rows, so the dashboard never looks blank.
const LISTS = [
  { key: 'overdue', label: 'Overdue', filter: 'Overdue', icon: 'alert', tone: 'red',
    empty: 'Nothing overdue. Nice work.', samples: ['Example: Pay the electricity bill', 'Example: Send the weekly report'] },
  { key: 'dueSoon', label: 'Due soon', filter: 'DueSoon', icon: 'clock', tone: 'amber',
    empty: 'Nothing due soon.', samples: ['Example: Book the dentist', 'Example: Prepare Monday’s slides'] },
  { key: 'pending', label: 'Pending', filter: 'Pending', icon: 'calendar', tone: 'neutral',
    empty: 'No pending todos yet.', samples: ['Example: Plan the weekend trip', 'Example: Clean up the inbox'] },
];

function VerifyBanner({ email }) {
  // Same key as the Profile page: both buttons send the same email, so they share one cooldown.
  const cooldown = useCooldown(`verify-email:${email.toLowerCase()}`, 60);
  const [busy, setBusy] = useState(false);
  const [sent, setSent] = useState(false);
  const send = async () => {
    setBusy(true);
    try { await authApi.requestEmailVerification(); toast.success('Verification email sent'); setSent(true); cooldown.start(); }
    catch (e) { notify.error(e); }
    finally { setBusy(false); }
  };
  const label = cooldown.active ? `Resend in ${cooldown.left}s` : sent ? 'Resend email' : 'Send verification email';
  return (
    <div className="banner">
      <p>{sent || cooldown.active ? 'Verification email sent. Check your inbox, or your Spam folder if you can’t find it.' : 'Your email is not verified yet.'}</p>
      <button type="button" className="btn small" onClick={send} disabled={busy || cooldown.active}>{label}</button>
    </div>
  );
}

function Ring({ value, max, label }) {
  const [drawn, setDrawn] = useState(false);
  useEffect(() => { const raf = requestAnimationFrame(() => setDrawn(true)); return () => cancelAnimationFrame(raf); }, []);
  const radius = 36;
  const circ = 2 * Math.PI * radius;
  const pct = max > 0 ? Math.min(1, value / max) : 0;
  return (
    <div className="ring" role="img" aria-label={label ?? `${value} of ${max} active todo slots used`}>
      <svg viewBox="0 0 88 88" aria-hidden="true">
        <circle className="ring-track" cx="44" cy="44" r={radius} />
        <circle className="ring-fill" cx="44" cy="44" r={radius} strokeDasharray={`${drawn ? pct * circ : 0} ${circ}`} />
      </svg>
      <span className="ring-text"><CountUp value={value} duration={900} /><small>/{max}</small></span>
    </div>
  );
}

function ListTile({ list, index, data, loading, onComplete, onReschedule }) {
  const section = data?.[list.key];
  const items = section?.items ?? [];
  const { requestFocus, focusedTodoId } = usePomodoro();
  return (
    <section className={`tile tile-list tone-${list.tone}`} style={{ '--i': index }}>
      <header className="tile-head">
        <span className="tile-icon"><Icon name={list.icon} /></span>
        <h2>{list.label}</h2>
        <span className="tile-count"><CountUp value={section?.total ?? 0} duration={500} /></span>
      </header>

      {items.length > 0 ? (
        <ul className="todo-list">
          {items.map((t, i) => <TodoRow key={t.id} todo={t} index={i} compact onComplete={onComplete} onReschedule={onReschedule} onFocus={requestFocus} focusing={focusedTodoId === t.id} />)}
        </ul>
      ) : (
        <>
          <ul className={`todo-list ghosts ${loading ? 'is-loading' : ''}`} aria-hidden="true">
            {list.samples.map((name) => (
              <li className="todo-row ghost" key={name}>
                <span className="todo-check" />
                <div className="todo-main"><p className="todo-title">{name}</p></div>
              </li>
            ))}
          </ul>
          {!loading && <p className="tile-empty">{list.empty}</p>}
        </>
      )}

      {(section?.total ?? 0) > 0 && (
        <Link to={`/todos?status=${list.filter}`} className="text-link tile-more">View all {section.total}</Link>
      )}
    </section>
  );
}

export default function Dashboard() {
  const { user } = useAuth();
  const { progress, unread, version, refreshProgress, refreshUnread } = useAppData();
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [modal, setModal] = useState(null); // { type: 'create' | 'reschedule', todo }

  const load = useCallback(() => {
    todosApi.dashboard(4)
      .then((d) => { setData(d); setError(''); })
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  }, []);
  // Also reload when the email gets verified: the old 403 must not stay on screen.
  useEffect(load, [load, version, user.emailVerified]);

  const refresh = () => { load(); refreshProgress(); refreshUnread(); };
  const complete = async (todo) => {
    try { await todosApi.complete(todo.id); toast.success('Todo completed'); refresh(); }
    catch (e) { notify.error(e); }
  };

  const today = new Date().toLocaleDateString([], { weekday: 'long', month: 'long', day: 'numeric' });
  const toNext = progress?.nextLevel != null && progress?.pointsToNextLevel != null;
  // The daily-limit card exists only while the server has a daily limit configured (assumed on until progress loads)
  const hasDaily = progress ? progress.fullPointsPerDay != null : true;
  const dailyUsed = progress?.completionsToday ?? 0;
  const dailyMax = progress?.fullPointsPerDay ?? 0;
  const dailyReached = Boolean(progress) && dailyUsed >= dailyMax;

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Hi, {user.firstName}</h1>
          <p className="muted">{today}</p>
        </div>
        <button type="button" className="btn primary" onClick={() => setModal({ type: 'create' })}><Icon name="plus" /> New todo</button>
      </div>

      {!user.emailVerified && <VerifyBanner email={user.email} />}
      {error && <p className="form-error" role="alert">{error}</p>}

      <div className={`bento${hasDaily ? ' bento-stats' : ''}`}>
        <section className="tile tile-stat tone-green" style={{ '--i': 0 }}>
          <p className="tile-label"><Icon name="star" /> Level</p>
          <p className="tile-big">{progress ? <CountUp value={progress.level} /> : '–'}</p>
          <p className="muted">
            {progress ? `${progress.points} points${toNext ? ` · ${progress.pointsToNextLevel} to level ${progress.nextLevel}` : ' · top level'}` : 'Loading…'}
          </p>
        </section>

        <section className="tile tile-stat tone-amber" style={{ '--i': 1 }}>
          <p className="tile-label"><Icon name="check" /> Active slots</p>
          <Ring value={progress?.activeTodos ?? 0} max={progress?.maxActiveTodos ?? 0} />
        </section>

        <Link to="/notifications" className="tile tile-stat tile-link tone-neutral" style={{ '--i': 2 }}>
          <p className="tile-label"><Icon name="bell" /> Unread</p>
          <p className="tile-big"><CountUp value={unread} /></p>
          <p className="muted">{unread === 0 ? 'You are all caught up' : 'Open notifications'}</p>
        </Link>

        {hasDaily && (
          <section className={`tile tile-stat ${dailyReached ? 'tone-amber' : 'tone-green'}`} style={{ '--i': 3 }}
            title="Scored todos you complete today earn full points up to the daily limit, and less after it. The day follows UTC.">
            <p className="tile-label"><Icon name="calendar" /> Full points today</p>
            {progress
              ? <Ring value={Math.min(dailyUsed, dailyMax)} max={dailyMax} label={`${Math.min(dailyUsed, dailyMax)} of ${dailyMax} full-point todos used today`} />
              : <p className="tile-big">–</p>}
            <p className="muted">
              {!progress ? 'Loading…'
                : dailyReached ? `Limit reached · next ones earn ${Math.round(progress.dailyPointsRatio * 100)}%`
                : `${dailyMax - dailyUsed} left at full points`}
            </p>
          </section>
        )}

        <button type="button" className="tile tile-add" style={{ '--i': hasDaily ? 4 : 3 }} onClick={() => setModal({ type: 'create' })}>
          <span className="tile-add-icon"><Icon name="plus" /></span>
          <span>Add a todo</span>
        </button>
      </div>

      <div className="bento bento-lists">
        {LISTS.map((list, i) => (
          <ListTile key={list.key} index={i} list={list} data={data} loading={loading} onComplete={complete}
            onReschedule={(todo) => setModal({ type: 'reschedule', todo })} />
        ))}
      </div>

      {modal?.type === 'create' && <TodoModal onClose={() => setModal(null)} onSaved={() => { setModal(null); refresh(); }} />}
      {modal?.type === 'reschedule' && (
        <DateDialog title="Change due date" confirmLabel="Save date" initial={modal.todo.dueOnUtc}
          onClose={() => setModal(null)}
          onConfirm={async (due) => { await todosApi.reschedule(modal.todo.id, due); toast.success('Due date updated'); setModal(null); refresh(); }} />
      )}
    </>
  );
}
