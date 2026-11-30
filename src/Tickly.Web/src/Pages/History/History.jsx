import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { progressApi } from '../../api';
import { errorMessage } from '../../api/client';
import { notify } from '../../notify';
import Icon from '../../Components/Icon';
import Modal from '../../Components/Modal';

// Score events are stored as UTC timestamps, so day grouping and day deletion
// use the same UTC calendar date.
const dateKey = (value) => new Date(value).toISOString().slice(0, 10);
const dateLabel = (key) => new Intl.DateTimeFormat(undefined, {
  weekday: 'long', month: 'long', day: 'numeric', year: 'numeric',
}).format(new Date(`${key}T00:00:00`));
const dateTime = (value) => new Intl.DateTimeFormat(undefined, {
  hour: 'numeric', minute: '2-digit',
}).format(new Date(value));

export default function History() {
  const [items, setItems] = useState([]);
  const [cursor, setCursor] = useState(null);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [error, setError] = useState('');
  const [selectionMode, setSelectionMode] = useState(false);
  const [selectedIds, setSelectedIds] = useState(() => new Set());
  const [confirm, setConfirm] = useState(null);
  const [deleting, setDeleting] = useState(false);

  const load = useCallback(async (next = null) => {
    if (next) setLoadingMore(true); else setLoading(true);
    try {
      const result = await progressApi.history({ cursor: next, limit: 20 });
      setItems((previous) => next ? [...previous, ...result.items] : result.items);
      setCursor(result.nextCursor);
      setError('');
    } catch (e) { setError(errorMessage(e)); }
    finally { setLoading(false); setLoadingMore(false); }
  }, []);

  useEffect(() => { load(); }, [load]);

  const groups = useMemo(() => items.reduce((all, item) => {
    const key = dateKey(item.createdOnUtc);
    if (!all.length || all[all.length - 1].key !== key) all.push({ key, label: dateLabel(key), items: [] });
    all[all.length - 1].items.push(item);
    return all;
  }, []), [items]);

  const toggleSelected = (id) => setSelectedIds((previous) => {
    const next = new Set(previous);
    if (next.has(id)) next.delete(id); else next.add(id);
    return next;
  });

  const visibleIds = items.map((item) => item.id);
  const allVisibleSelected = visibleIds.length > 0 && visibleIds.every((id) => selectedIds.has(id));
  const toggleAllVisible = () => setSelectedIds((previous) => {
    const next = new Set(previous);
    if (allVisibleSelected) visibleIds.forEach((id) => next.delete(id));
    else visibleIds.forEach((id) => next.add(id));
    return next;
  });

  const exitSelection = () => {
    setSelectionMode(false);
    setSelectedIds(new Set());
  };

  const performDelete = async () => {
    if (!confirm || deleting) return;
    setDeleting(true);
    try {
      if (confirm.type === 'all') {
        const result = await progressApi.clearHistory();
        notify.success(Number.isFinite(result?.clearedCount)
          ? `${result.clearedCount} history ${result.clearedCount === 1 ? 'entry' : 'entries'} deleted`
          : 'History cleared');
      } else if (confirm.type === 'day') {
        const result = await progressApi.clearHistoryByDay(confirm.date);
        notify.success(Number.isFinite(result?.clearedCount)
          ? `${result.clearedCount} history ${result.clearedCount === 1 ? 'entry' : 'entries'} deleted`
          : `History for ${dateLabel(confirm.date)} deleted`);
      } else {
        const count = selectedIds.size;
        await progressApi.deleteSelectedHistory([...selectedIds]);
        notify.success(count === 1 ? '1 selected entry deleted' : `${count} selected entries deleted`);
      }
      setConfirm(null);
      exitSelection();
      await load();
    } catch (e) {
      notify.error(e);
    } finally {
      setDeleting(false);
    }
  };

  const confirmation = confirm?.type === 'all'
    ? { title: 'Clear all history?', body: 'Every history entry will be permanently deleted. Your current points balance and completed todos will not change.', action: 'Clear all history' }
    : confirm?.type === 'day'
      ? { title: 'Delete this day?', body: `All ${confirm.count} ${confirm.count === 1 ? 'entry' : 'entries'} from ${dateLabel(confirm.date)} will be permanently deleted. Your points balance will not change.`, action: 'Delete day' }
      : { title: 'Delete selected entries?', body: `${selectedIds.size} selected ${selectedIds.size === 1 ? 'entry' : 'entries'} will be permanently deleted. Your points balance will not change.`, action: 'Delete selected' };

  return (
    <>
      <div className="page-head history-head">
        <div><p className="eyebrow">YOUR PROGRESS</p><h1>History</h1><p className="muted">A record of the points you’ve earned along the way.</p></div>
        <div className="history-head-actions">
          {items.length > 0 && (
            <>
              <button type="button" className={`btn ${selectionMode ? 'primary' : ''}`} onClick={() => selectionMode ? exitSelection() : setSelectionMode(true)}>
                <Icon name={selectionMode ? 'x' : 'check'} /><span>{selectionMode ? 'Cancel selection' : 'Select entries'}</span>
              </button>
              <button type="button" className="btn utility-action danger-action" onClick={() => setConfirm({ type: 'all' })} disabled={deleting}>
                <Icon name="trash" /><span>Clear all history</span>
              </button>
            </>
          )}
          <div className="history-total"><span className="history-total-icon"><Icon name="history" /></span><span><strong>{items.length}</strong><small>Loaded events</small></span></div>
        </div>
      </div>

      {error && <div className="form-error" role="alert">{error} <button className="link-btn" type="button" onClick={() => load()}>Try again</button></div>}

      {groups.length > 0 ? (
        <div className="history-feed">
          {groups.map((group) => (
            <section className="history-day" key={group.key}>
              <div className="history-day-head">
                <div className="history-day-title"><h2>{group.label}</h2><span>{group.items.length} {group.items.length === 1 ? 'entry' : 'entries'}</span></div>
                {!selectionMode && <button type="button" className="btn small danger-action history-day-delete" onClick={() => setConfirm({ type: 'day', date: group.key, count: group.items.length })} disabled={deleting}>
                  <Icon name="trash" /><span>Delete day</span>
                </button>}
              </div>
              <div className="history-list">
                {group.items.map((item) => {
                  const completed = item.type === 'todo.completed';
                  return (
                    <article className={`history-entry ${completed ? 'earned' : 'deducted'} ${selectedIds.has(item.id) ? 'is-selected' : ''}`} key={item.id}>
                      {selectionMode ? (
                        <label className="history-select-control" aria-label={`Select ${item.description}`}>
                          <input type="checkbox" checked={selectedIds.has(item.id)} onChange={() => toggleSelected(item.id)} />
                          <span className="history-custom-check"><Icon name="check" /></span>
                        </label>
                      ) : <span className="history-entry-icon"><Icon name={completed ? 'check' : 'alert'} /></span>}
                      <div className="history-entry-main">
                        <strong>{item.description}</strong>
                        {item.todoTitle && <span className="history-todo">{item.todoTitle}</span>}
                        <time>{dateTime(item.createdOnUtc)}</time>
                      </div>
                      <span className="history-points">{item.points > 0 ? '+' : ''}{item.points} <small>pts</small></span>
                    </article>
                  );
                })}
              </div>
            </section>
          ))}
        </div>
      ) : !loading && !error ? (
        <section className="history-empty panel">
          <span className="history-empty-icon"><Icon name="history" /></span>
          <h2>Your story starts here</h2>
          <p className="muted">Complete a todo to earn points. Every scoring event will show up here.</p>
          <Link className="btn primary" to="/todos">Explore your todos <Icon name="arrow" /></Link>
        </section>
      ) : loading ? <p className="empty panel">Loading your history…</p> : null}

      {cursor && <div className="pager"><button type="button" className="btn" disabled={loadingMore} onClick={() => load(cursor)}>{loadingMore ? 'Loading…' : 'Load older activity'} <Icon name="arrow" /></button></div>}

      {selectionMode && items.length > 0 && (
        <div className="history-selection-bar" role="region" aria-label="History selection actions">
          <div className="history-selection-summary"><strong>{selectedIds.size} selected</strong><span>Choose entries to delete</span></div>
          <div className="history-selection-actions">
            <button type="button" className="btn small ghost" onClick={toggleAllVisible}>{allVisibleSelected ? 'Deselect visible' : 'Select visible'}</button>
            <button type="button" className="btn small danger" disabled={selectedIds.size === 0 || deleting} onClick={() => setConfirm({ type: 'selected' })}><Icon name="trash" />Delete selected</button>
          </div>
        </div>
      )}

      {confirm && confirmation && (
        <Modal title={confirmation.title} onClose={() => !deleting && setConfirm(null)} narrow>
          <p className="muted">{confirmation.body}</p>
          <div className="modal-actions">
            <button type="button" className="btn ghost" onClick={() => setConfirm(null)} disabled={deleting}>Cancel</button>
            <button type="button" className="btn danger" onClick={performDelete} disabled={deleting}>{deleting ? 'Deleting…' : confirmation.action}</button>
          </div>
        </Modal>
      )}
    </>
  );
}
