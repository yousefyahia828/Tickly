import { Fragment, useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { toast } from 'react-toastify';
import { priorityToInt, todosApi } from '../../api';
import { errorMessage } from '../../api/client';
import { notify } from '../../notify';
import { useAppData } from '../../context/AppDataContext';
import { usePomodoro } from '../../context/PomodoroContext';
import Icon from '../../Components/Icon';
import Modal from '../../Components/Modal';
import Select from '../../Components/ui/Select';
import TodoRow from '../../Components/Todo/TodoRow';
import TodoModal from '../../Components/Todo/TodoModal';
import DateDialog from '../../Components/Todo/DateDialog';
import PriorityDialog from '../../Components/Todo/PriorityDialog';

const STATUS_OPTIONS = [
  { value: '', label: 'All statuses' }, { value: 'Active', label: 'Active' },
  { value: 'Pending', label: 'Pending', tone: 'neutral' }, { value: 'DueSoon', label: 'Due soon', tone: 'amber' },
  { value: 'Overdue', label: 'Overdue', tone: 'red' }, { value: 'Completed', label: 'Completed', tone: 'green' },
];
const PRIORITY_OPTIONS = [
  { value: '', label: 'Any priority' }, { value: 'Low', label: 'Low', tone: 'green' },
  { value: 'Medium', label: 'Medium', tone: 'amber' }, { value: 'High', label: 'High', tone: 'red' },
];
const SORT_OPTIONS = [
    { value: '', label: 'Default order' }, { value: 'DueDate', label: 'Due date' },
    { value: 'Priority', label: 'Priority' }, { value: 'CreatedOn', label: 'Created' },
];
const DIRECTION_OPTIONS = [{ value: '', label: 'Direction' }, { value: 'Asc', label: 'Ascending' }, { value: 'Desc', label: 'Descending' }];
const SCORING_OPTIONS = [
  { value: '', label: 'All todos' }, { value: 'true', label: 'Scored', tone: 'green' }, { value: 'false', label: 'No points', tone: 'neutral' },
];
// "Today", "Tomorrow" and "Next 7 days" are worked out in the browser's time zone and sent to the API as a UTC range,
// so the server never has to guess what day it is for the user. Only the name lives in the URL, which means
// an old link still means "today" tomorrow.
const dueRange = (name) => {
  const from = new Date();
  const to = new Date(from);
  if (name === 'today') {
    from.setHours(0, 0, 0, 0);
    to.setTime(from.getTime());
    to.setDate(to.getDate() + 1);
  } else if (name === 'tomorrow') {
    from.setHours(0, 0, 0, 0);
    from.setDate(from.getDate() + 1);
    to.setTime(from.getTime());
    to.setDate(to.getDate() + 1);
  } else if (name === 'week') {
    to.setDate(to.getDate() + 7);
  } else {
    return {};
  }
  return { dueFromUtc: from.toISOString(), dueToUtc: to.toISOString() };
};
const PAGE_SIZE = 10;

export default function Todos() {
  const [sp, setSp] = useSearchParams();
  const { refreshProgress, refreshUnread, version } = useAppData();
  const { requestFocus, focusedTodoId } = usePomodoro();
  const [result, setResult] = useState(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  const [modal, setModal] = useState(null); // { type: 'create'|'edit'|'reschedule'|'reopen'|'delete', todo }
  const [q, setQ] = useState(sp.get('searchTerms') ?? '');

  const get = (key, fallback = '') => sp.get(key) ?? fallback;
  const setParam = useCallback((key, value) => {
    setSp((prev) => {
      const next = new URLSearchParams(prev);
      if (value === '' || value == null) next.delete(key); else next.set(key, value);
      if (key !== 'page') next.delete('page');
      return next;
    }, { replace: true });
  }, [setSp]);

  // Several parameters in one update: two setParam calls in the same tick would both start from the same URL.
  const setParams = useCallback((changes) => {
    setSp((prev) => {
      const next = new URLSearchParams(prev);
      Object.entries(changes).forEach(([key, value]) => {
        if (value === '' || value == null) next.delete(key); else next.set(key, value);
      });
      next.delete('page');
      return next;
    }, { replace: true });
  }, [setSp]);

  // Debounce the search box into the URL.
  useEffect(() => {
    const t = setTimeout(() => { if (q !== get('searchTerms')) setParam('searchTerms', q.trim()); }, 300);
    return () => clearTimeout(t);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [q]);

  const query = sp.toString();
  const load = useCallback(() => {
    setLoading(true);
    const p = new URLSearchParams(query);
    todosApi.list({
      searchTerms: p.get('searchTerms') ?? '', status: p.get('status') ?? '', priority: p.get('priority') ?? '', isScored: p.get('isScored') ?? '',
      sortBy: p.get('sortBy') ?? '', sortDirection: p.get('sortDirection') ?? '',
      page: p.get('page') ?? 1, pageSize: PAGE_SIZE,
      ...dueRange(p.get('due')),
    }).then((r) => { setResult(r); setError(''); })
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false));
  }, [query, version]);
  useEffect(load, [load]);

  const refresh = () => { setModal(null); load(); refreshProgress(); refreshUnread(); };
  const act = (fn, okMessage) => async (todo) => {
    try { await fn(todo); toast.success(okMessage); refresh(); } catch (e) { notify.error(e); }
  };
  const page = result?.page ?? 1;
  // Quick filters only touch the due range and the Overdue status; other filters stay as they are.
  const keepStatus = get('status') === 'Overdue' ? '' : get('status');
  const quickFilters = [
    { label: 'All', on: !get('due') && get('status') !== 'Overdue', change: { due: '', status: keepStatus } },
    { label: 'Today', on: get('due') === 'today', change: { due: 'today', status: keepStatus } },
    { label: 'Tomorrow', on: get('due') === 'tomorrow', change: { due: 'tomorrow', status: keepStatus } },
    { label: 'Next 7 days', on: get('due') === 'week', change: { due: 'week', status: keepStatus } },
    { label: 'Overdue', on: get('status') === 'Overdue', change: { due: '', status: 'Overdue' } },
  ];
  const clearCompleted = async () => {
    try {
      const { deletedCount, skippedCount } = await todosApi.clearCompleted();
      const pending = skippedCount > 0 ? `${skippedCount} still being scored, try again in a moment` : '';
      if (deletedCount > 0) toast.success(`${deletedCount === 1 ? '1 completed todo' : `${deletedCount} completed todos`} deleted${pending ? ` · ${pending}` : ''}`);
      else toast.info(pending || 'There are no completed todos to clear');
      refresh();
    } catch (e) { setModal(null); notify.error(e); }
  };
  // Completed todos are listed after the active ones: label the place where they start.
  const isDone = (t) => t.isCompleted || t.status === 'Completed';
  const showCompletedDivider = (t, i) => isDone(t) && (i === 0 ? get('status') !== 'Completed' : !isDone(result.items[i - 1]));

  return (
    <>
      <div className="page-head">
        <h1>Todos</h1>
        <div className="ntile-actions">
          <button type="button" className="btn utility-action danger-action" onClick={() => setModal({ type: 'clear-completed' })}><Icon name="archive" /><span>Delete completed</span></button>
          <button type="button" className="btn primary" onClick={() => setModal({ type: 'create' })}><Icon name="plus" /> New todo</button>
        </div>
      </div>

      <div className="quick-filters" role="group" aria-label="Quick filters">
        {quickFilters.map((f) => (
          <button key={f.label} type="button" className={f.on ? 'is-active' : ''} aria-pressed={f.on} onClick={() => setParams(f.change)}>{f.label}</button>
        ))}
      </div>

      <section className="filters">
        <input type="search" placeholder="Search todos" aria-label="Search todos" value={q} onChange={(e) => setQ(e.target.value)} />
        <Select label="Status" value={get('status')} onChange={(v) => setParam('status', v)} options={STATUS_OPTIONS} />
        <Select label="Priority" value={get('priority')} onChange={(v) => setParam('priority', v)} options={PRIORITY_OPTIONS} />
        <Select label="Scoring" value={get('isScored')} onChange={(v) => setParam('isScored', v)} options={SCORING_OPTIONS} />
        <Select label="Sort by" value={get('sortBy')} onChange={(v) => setParams(v ? { sortBy: v } : { sortBy: '', sortDirection: '' })} options={SORT_OPTIONS} />
        {get('sortBy') && <Select label="Direction" value={get('sortDirection')} onChange={(v) => setParam('sortDirection', v)} options={DIRECTION_OPTIONS} />}
      </section>

      {error && <p className="form-error" role="alert">{error}</p>}

      <section className="panel">
        {result?.items.length ? (
          <ul className={`todo-list ${loading ? 'is-loading' : ''}`}>
            {result.items.map((t, i) => (
              <Fragment key={t.id}>
              {showCompletedDivider(t, i) && <li className="todo-divider" aria-hidden="true">Completed</li>}
              <TodoRow todo={t} index={i}
                onComplete={act((todo) => todosApi.complete(todo.id), 'Todo completed')}
                onReopen={(todo) => setModal({ type: 'reopen', todo })}
                onEdit={(todo) => setModal({ type: 'edit', todo })}
                onChangePriority={(todo) => setModal({ type: 'priority', todo })}
                onReschedule={(todo) => setModal({ type: 'reschedule', todo })}
                onDelete={(todo) => setModal({ type: 'delete', todo })}
                onFocus={requestFocus} focusing={focusedTodoId === t.id} />
              </Fragment>
            ))}
          </ul>
        ) : (
          <p className="empty">{loading ? 'Loading…' : 'No todos match these filters.'}</p>
        )}
      </section>

      {result && result.totalCount > 0 && (
        <nav className="pager" aria-label="Pagination">
          <button type="button" className="btn small" disabled={!result.hasPreviousPage} onClick={() => setParam('page', String(page - 1))}>Previous</button>
          <span className="muted">Page {page} of {Math.max(1, Math.ceil(result.totalCount / result.pageSize))} · {result.totalCount} todos</span>
          <button type="button" className="btn small" disabled={!result.hasNextPage} onClick={() => setParam('page', String(page + 1))}>Next</button>
        </nav>
      )}

      {(modal?.type === 'create' || modal?.type === 'edit') && <TodoModal todo={modal.todo} onClose={() => setModal(null)} onSaved={refresh} />}
      {modal?.type === 'reschedule' && (
        <DateDialog title="Change due date" confirmLabel="Save date" initial={modal.todo.dueOnUtc} onClose={() => setModal(null)}
          onConfirm={async (due) => { await todosApi.reschedule(modal.todo.id, due); toast.success('Due date updated'); refresh(); }} />
      )}
      {modal?.type === 'priority' && (
        <PriorityDialog todo={modal.todo} onClose={() => setModal(null)}
          onConfirm={async (priority) => { await todosApi.changePriority(modal.todo.id, priorityToInt(priority)); toast.success('Priority updated'); refresh(); }} />
      )}
      {modal?.type === 'reopen' && (
        <DateDialog title="Reopen todo" confirmLabel="Reopen" optional onClose={() => setModal(null)}
          note={modal.todo.isScored !== false ? 'This todo already earned its points. Reopening it does not change them, and it will not earn points again.' : undefined}
          onConfirm={async (due) => { await todosApi.reopen(modal.todo.id, due); toast.success('Todo reopened'); refresh(); }} />
      )}
      {modal?.type === 'clear-completed' && (
        <Modal title="Clear completed todos" onClose={() => setModal(null)} narrow>
          <p className="muted">Every completed todo will be permanently deleted. Points you have earned stay. This can’t be undone.</p>
          <div className="modal-actions">
            <button type="button" className="btn ghost" onClick={() => setModal(null)}>Keep them</button>
            <button type="button" className="btn danger" onClick={clearCompleted}>Delete completed</button>
          </div>
        </Modal>
      )}
      {modal?.type === 'delete' && (
        <Modal title="Delete todo" onClose={() => setModal(null)} narrow>
          <p className="muted">“{modal.todo.title}” will be permanently deleted.</p>
          <div className="modal-actions">
            <button type="button" className="btn ghost" onClick={() => setModal(null)}>Keep it</button>
            <button type="button" className="btn danger" onClick={act((t) => todosApi.remove(t.id), 'Todo deleted').bind(null, modal.todo)}>Delete todo</button>
          </div>
        </Modal>
      )}
    </>
  );
}
