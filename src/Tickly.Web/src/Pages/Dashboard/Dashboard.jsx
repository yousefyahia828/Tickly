import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { authApi, todosApi } from '../../api';
import { errorMessage } from '../../api/client';
import { useAuth } from '../../context/AuthContext';
import { useAppData } from '../../context/AppDataContext';
import Icon from '../../Components/Icon';
import TodoRow from '../../Components/Todo/TodoRow';
import TodoModal from '../../Components/Todo/TodoModal';
import DateDialog from '../../Components/Todo/DateDialog';

const SECTIONS = [
  ['overdue', 'Overdue', 'Overdue'],
  ['dueSoon', 'Due soon', 'DueSoon'],
  ['pending', 'Pending', 'Pending'],
];

function VerifyBanner() {
  const [state, setState] = useState('idle');
  const [error, setError] = useState('');
  const send = async () => {
    setState('busy'); setError('');
    try { await authApi.requestEmailVerification(); setState('sent'); }
    catch (e) { setError(errorMessage(e)); setState('idle'); }
  };
  return (
    <div className="banner">
      <p>{state === 'sent' ? 'Verification email sent. Check your inbox.' : 'Your email is not verified yet.'}</p>
      {state !== 'sent' && <button type="button" className="btn small" onClick={send} disabled={state === 'busy'}>Send verification email</button>}
      {error && <p className="form-error">{error}</p>}
    </div>
  );
}

export default function Dashboard() {
  const { user } = useAuth();
  const { progress, refreshProgress, refreshUnread } = useAppData();
  const [data, setData] = useState(null);
  const [error, setError] = useState('');
  const [modal, setModal] = useState(null); // { type: 'create' | 'reopen', todo }

  const load = useCallback(() => {
    todosApi.dashboard(5).then(setData).catch((e) => setError(errorMessage(e)));
  }, []);
  useEffect(load, [load]);

  const refresh = () => { load(); refreshProgress(); refreshUnread(); };
  const complete = async (todo) => {
    try { await todosApi.complete(todo.id); refresh(); } catch (e) { setError(errorMessage(e)); }
  };

  const used = progress ? Math.min(100, Math.round((progress.activeTodos / Math.max(1, progress.maxActiveTodos)) * 100)) : 0;
  const empty = data && SECTIONS.every(([key]) => data[key].total === 0);

  return (
    <>
      <div className="page-head">
        <h1>Hi, {user.firstName}</h1>
        <button type="button" className="btn primary" onClick={() => setModal({ type: 'create' })}><Icon name="plus" /> New todo</button>
      </div>

      {!user.emailVerified && <VerifyBanner />}
      {error && <p className="form-error" role="alert">{error}</p>}

      {progress && (
        <section className="panel progress">
          <div>
            <p className="big">Level {progress.level}</p>
            <p className="muted">{progress.points} points{progress.nextLevel != null && progress.pointsToNextLevel != null ? ` · ${progress.pointsToNextLevel} to level ${progress.nextLevel}` : ' · top level'}</p>
          </div>
          <div className="meter-wrap">
            <div className="meter" role="progressbar" aria-valuemin="0" aria-valuemax={progress.maxActiveTodos} aria-valuenow={progress.activeTodos}>
              <span style={{ width: `${used}%` }} />
            </div>
            <p className="muted">{progress.activeTodos} of {progress.maxActiveTodos} active todo slots used</p>
          </div>
        </section>
      )}

      {empty && <p className="empty">Nothing on your plate. Create a todo to get started.</p>}

      <div className="sections">
        {data && SECTIONS.map(([key, label, filter]) => (
          data[key].total > 0 && (
            <section className="panel" key={key}>
              <div className="panel-head">
                <h2>{label} <span className="count">{data[key].total}</span></h2>
                <Link to={`/todos?status=${filter}`} className="text-link">View all</Link>
              </div>
              <ul className="todo-list">
                {data[key].items.map((t) => (
                  <TodoRow key={t.id} todo={t} onComplete={complete} onReschedule={(todo) => setModal({ type: 'reschedule', todo })} />
                ))}
              </ul>
            </section>
          )
        ))}
      </div>

      {modal?.type === 'create' && <TodoModal onClose={() => setModal(null)} onSaved={() => { setModal(null); refresh(); }} />}
      {modal?.type === 'reschedule' && (
        <DateDialog title="Change due date" confirmLabel="Save date" initial={modal.todo.dueOnUtc}
          onClose={() => setModal(null)}
          onConfirm={async (iso) => { await todosApi.reschedule(modal.todo.id, iso); setModal(null); refresh(); }} />
      )}
    </>
  );
}
