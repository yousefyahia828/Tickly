import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { toast } from 'react-toastify';
import { todosApi } from '../../api';
import { errorMessage } from '../../api/client';
import { notify } from '../../notify';
import { useAppData } from '../../context/AppDataContext';
import Icon from '../../Components/Icon';
import Modal from '../../Components/Modal';
import TodoRow from '../../Components/Todo/TodoRow';
import TodoModal from '../../Components/Todo/TodoModal';
import DateDialog from '../../Components/Todo/DateDialog';

const STATUSES = [['', 'All'], ['Active', 'Active'], ['Pending', 'Pending'], ['DueSoon', 'Due soon'], ['Overdue', 'Overdue'], ['Completed', 'Completed']];
const SORTS = [['DueDate', 'Due date'], ['Priority', 'Priority'], ['CreatedOn', 'Created'], ['Relevance', 'Relevance']];
const PAGE_SIZE = 10;

export default function Todos() {
  const [sp, setSp] = useSearchParams();
  const { refreshProgress, refreshUnread, version } = useAppData();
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
      searchTerms: p.get('searchTerms') ?? '', status: p.get('status') ?? '', priority: p.get('priority') ?? '',
      sortBy: p.get('sortBy') ?? '', sortDirection: p.get('sortDirection') ?? '',
      page: p.get('page') ?? 1, pageSize: PAGE_SIZE,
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

  return (
    <>
      <div className="page-head">
        <h1>Todos</h1>
        <button type="button" className="btn primary" onClick={() => setModal({ type: 'create' })}><Icon name="plus" /> New todo</button>
      </div>

      <section className="filters">
        <input type="search" placeholder="Search todos" aria-label="Search todos" value={q} onChange={(e) => setQ(e.target.value)} />
        <select aria-label="Status" value={get('status')} onChange={(e) => setParam('status', e.target.value)}>
          {STATUSES.map(([v, l]) => <option key={v} value={v}>{l}</option>)}
        </select>
        <select aria-label="Priority" value={get('priority')} onChange={(e) => setParam('priority', e.target.value)}>
          <option value="">Any priority</option><option>Low</option><option>Medium</option><option>High</option>
        </select>
        <select aria-label="Sort by" value={get('sortBy')} onChange={(e) => setParam('sortBy', e.target.value)}>
          <option value="">Default order</option>
          {SORTS.map(([v, l]) => <option key={v} value={v}>{l}</option>)}
        </select>
        <select aria-label="Direction" value={get('sortDirection')} onChange={(e) => setParam('sortDirection', e.target.value)}>
          <option value="">Direction</option><option value="Asc">Ascending</option><option value="Desc">Descending</option>
        </select>
      </section>

      {error && <p className="form-error" role="alert">{error}</p>}

      <section className="panel">
        {result?.items.length ? (
          <ul className={`todo-list ${loading ? 'is-loading' : ''}`}>
            {result.items.map((t) => (
              <TodoRow key={t.id} todo={t}
                onComplete={act((todo) => todosApi.complete(todo.id), 'Todo completed')}
                onReopen={(todo) => setModal({ type: 'reopen', todo })}
                onEdit={(todo) => setModal({ type: 'edit', todo })}
                onReschedule={(todo) => setModal({ type: 'reschedule', todo })}
                onDelete={(todo) => setModal({ type: 'delete', todo })} />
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
          onConfirm={async (iso) => { await todosApi.reschedule(modal.todo.id, iso); toast.success('Due date updated'); refresh(); }} />
      )}
      {modal?.type === 'reopen' && (
        <DateDialog title="Reopen todo" confirmLabel="Reopen" optional onClose={() => setModal(null)}
          onConfirm={async (iso) => { await todosApi.reopen(modal.todo.id, iso); toast.success('Todo reopened'); refresh(); }} />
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
