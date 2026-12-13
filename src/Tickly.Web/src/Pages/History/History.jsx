import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { progressApi } from '../../api';
import { errorMessage } from '../../api/client';
import { notify } from '../../notify';
import Icon from '../../Components/Icon';
import Modal from '../../Components/Modal';
import SelectionBar from '../../Components/SelectionBar';
import useSelection, { selectableProps } from '../../hooks/useSelection';

// Score events are stored as UTC timestamps, so day grouping and day deletion
// use the same UTC calendar date.
const dateKey = (value) => new Date(value).toISOString().slice(0, 10);
const dateLabel = (key) => new Intl.DateTimeFormat(undefined, {
  weekday: 'long', month: 'long', day: 'numeric', year: 'numeric',
}).format(new Date(`${key}T00:00:00`));
// The UTC day behind a group key, as the [from, to) range the API wants.
const dayRange = (key) => {
  const from = new Date(`${key}T00:00:00.000Z`);
  return [from.toISOString(), new Date(from.getTime() + 24 * 3600 * 1000).toISOString()];
};
const dateTime = (value) => new Intl.DateTimeFormat(undefined, {
  hour: 'numeric', minute: '2-digit',
}).format(new Date(value));

export default function History() {
  const [items, setItems] = useState([]);
  const [cursor, setCursor] = useState(null);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [error, setError] = useState('');
  const selection = useSelection();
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

  const visibleIds = items.map((item) => item.id);
  const allVisibleSelected = selection.allSelected(visibleIds);
  const toggleAllVisible = () => selection.setMany(visibleIds, !allVisibleSelected);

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
        const result = await progressApi.clearHistoryByDay(...dayRange(confirm.date));
        notify.success(Number.isFinite(result?.clearedCount)
          ? `${result.clearedCount} history ${result.clearedCount === 1 ? 'entry' : 'entries'} deleted`
          : `History for ${dateLabel(confirm.date)} deleted`);
      } else {
        const result = await progressApi.clearSelectedHistory([...selection.selected]);
        const count = Number.isFinite(result?.clearedCount) ? result.clearedCount : selection.count;
        notify.success(count === 1 ? '1 selected entry deleted' : `${count} selected entries deleted`);
      }
      setConfirm(null);
      selection.exit();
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
      : { title: 'Delete selected entries?', body: `${selection.count} selected ${selection.count === 1 ? 'entry' : 'entries'} will be permanently deleted. Your points balance will not change.`, action: 'Delete selected' };

  return (
    <>
      <div className="page-head history-head">
        <div><p className="eyebrow">YOUR PROGRESS</p><h1>History</h1><p className="muted">A record of the points you’ve earned along the way.</p></div>
        <div className="history-head-actions">
          {items.length > 0 && (
            <>
              <button type="button" className={`btn ${selection.active ? 'primary' : ''}`} onClick={() => selection.active ? selection.exit() : selection.enter()}>
                <Icon name={selection.active ? 'x' : 'check'} /><span>{selection.active ? 'Cancel selection' : 'Select entries'}</span>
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
                {selection.active ? (
                  <button type="button" className="btn small ghost history-day-delete" onClick={() => {
                    const ids = group.items.map((item) => item.id);
                    selection.setMany(ids, !selection.allSelected(ids));
                  }}>
                    <Icon name="check" /><span>{selection.allSelected(group.items.map((item) => item.id)) ? 'Deselect day' : 'Select day'}</span>
                  </button>
                ) : (
                  <button type="button" className="btn small danger-action history-day-delete" onClick={() => setConfirm({ type: 'day', date: group.key, count: group.items.length })} disabled={deleting}>
                    <Icon name="trash" /><span>Delete day</span>
                  </button>
                )}
              </div>
              <div className="history-list">
                {group.items.map((item) => {
                  const completed = item.type === 'todo.completed';
                  return (
                    <article key={item.id}
                      className={`history-entry ${completed ? 'earned' : 'deducted'}${selection.active ? ' selectable' : ''}${selection.isSelected(item.id) ? ' is-selected' : ''}`}
                      {...selectableProps(selection, item.id, `Select ${item.description}`)}>
                      {selection.active
                        ? <span className="select-box" aria-hidden="true"><Icon name="check" /></span>
                        : <span className="history-entry-icon"><Icon name={completed ? 'check' : 'alert'} /></span>}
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

      {selection.active && items.length > 0 && (
        <SelectionBar label="History selection actions" count={selection.count} hint="Tap entries to select them"
          allSelected={allVisibleSelected} onToggleAll={toggleAllVisible} busy={deleting}
          onDelete={() => setConfirm({ type: 'selected' })} />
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
