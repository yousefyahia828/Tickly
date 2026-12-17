import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { toast } from 'react-toastify';
import { notificationsApi } from '../../api';
import { errorMessage } from '../../api/client';
import { notify } from '../../notify';
import { useAppData } from '../../context/AppDataContext';
import Icon from '../../Components/Icon';
import Modal from '../../Components/Modal';
import SelectionBar from '../../Components/SelectionBar';
import useSelection, { selectableProps } from '../../hooks/useSelection';
import { typeMeta } from '../../notificationMeta';
import { applyNotificationChange, asUtc, dueText, isNotFound, readNotificationBody, timeAgo } from '../../utils';

const LIMIT = 20;

// Notifications are grouped by the reader's own calendar day (local time), and a day is deleted as the
// range of instants from one local midnight to the next, so "Delete day" removes exactly what the group shows.
const pad = (n) => String(n).padStart(2, '0');
const dayKey = (value) => {
  const d = value instanceof Date ? value : new Date(asUtc(value));
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
};
const dayStart = (key, plusDays = 0) => {
  const [y, m, d] = key.split('-').map(Number);
  return new Date(y, m - 1, d + plusDays);
};
const dayLabel = (key) => {
  const now = new Date();
  if (key === dayKey(now)) return 'Today';
  const yesterday = new Date(now.getFullYear(), now.getMonth(), now.getDate() - 1);
  if (key === dayKey(yesterday)) return 'Yesterday';
  return new Intl.DateTimeFormat(undefined, { weekday: 'long', month: 'long', day: 'numeric', year: 'numeric' }).format(dayStart(key));
};

function Tile({ n, onRead, onDismiss, index, selection }) {
  const meta = typeMeta(n.type);
  const { todo, text } = readNotificationBody(n);
  const selecting = selection.active;
  return (
    <li className={`ntile tone-${meta.tone} ${n.isRead ? 'is-read' : 'unread'}${selecting ? ' selectable' : ''}${selection.isSelected(n.id) ? ' is-selected' : ''}`}
      style={{ '--i': index }} {...selectableProps(selection, n.id, `Select notification: ${n.title}`)}>
      <div className="ntile-top">
        <span className="ntile-icon"><Icon name={meta.icon} /></span>
        <span className="ntile-label">{meta.label}</span>
        {selecting
          ? <span className="select-box" aria-hidden="true"><Icon name="check" /></span>
          : !n.isRead && <span className="ntile-dot" role="img" aria-label="Unread" />}
      </div>

      <h3 className="ntile-title">{n.title}</h3>

      {todo ? (
        <div className="ntile-todo">
          <p className="ntile-todo-title">{todo.title}</p>
          {todo.description ? <p className="ntile-todo-desc">{todo.description}</p> : null}
          <p className="ntile-chips">
            {todo.priority ? <span className={`chip prio-${String(todo.priority).toLowerCase()}`}>{todo.priority}</span> : null}
            {todo.dueOnUtc ? <span className="chip">{dueText(todo.dueOnUtc)}</span> : null}
          </p>
        </div>
      ) : text ? <p className="ntile-text">{text}</p> : null}

      <div className="ntile-foot">
        <time className="muted">{timeAgo(n.createdOnUtc)}</time>
        {!selecting && (
          <span className="ntile-actions">
            {todo && <Link className="text-link" to={`/todos?searchTerms=${encodeURIComponent(todo.title)}`}>Open</Link>}
            {!n.isRead && <button type="button" className="btn small" onClick={() => onRead(n)}>Mark read</button>}
            <button type="button" className="icon-btn danger" aria-label="Dismiss notification" title="Dismiss" onClick={() => onDismiss(n)}><Icon name="x" /></button>
          </span>
        )}
      </div>
    </li>
  );
}

export default function Notifications() {
  const { unread, refreshUnread, subscribeNotifications, subscribeNotificationChanges, announceNotificationChange, version } = useAppData();
  const [items, setItems] = useState([]);
  const [cursor, setCursor] = useState(null);
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [confirm, setConfirm] = useState(null); // { type: 'all' } | { type: 'day', key } | { type: 'selected' }
  const [deleting, setDeleting] = useState(false);
  const selection = useSelection();

  const load = useCallback(async (nextCursor = null) => {
    setLoading(true);
    try {
      const res = await notificationsApi.list({ cursor: nextCursor, unreadOnly: unreadOnly || '', limit: LIMIT });
      setItems((prev) => (nextCursor ? [...prev, ...res.items] : res.items));
      setCursor(res.nextCursor);
      setError('');
    } catch (e) { setError(errorMessage(e)); }
    finally { setLoading(false); }
  }, [unreadOnly]);
  useEffect(() => { load(); }, [load, version]);

  // New notifications pushed over SignalR appear at the top without a reload.
  useEffect(() => subscribeNotifications((n) => {
    setItems((prev) => (prev.some((x) => x.id === n.id) ? prev : [n, ...prev]));
  }), [subscribeNotifications]);

  // Read / dismiss / clear done here or in the bell menu: every change goes through the same announcement,
  // so this list never disagrees with the bell.
  useEffect(() => subscribeNotificationChanges((change) => {
    setItems((prev) => applyNotificationChange(prev, change));
  }), [subscribeNotificationChanges]);

  const groups = useMemo(() => items.reduce((all, item) => {
    const key = dayKey(item.createdOnUtc);
    if (!all.length || all[all.length - 1].key !== key) all.push({ key, label: dayLabel(key), items: [] });
    all[all.length - 1].items.push(item);
    return all;
  }, []), [items]);

  const visibleIds = items.map((n) => n.id);
  const allVisibleSelected = selection.allSelected(visibleIds);

  const markRead = async (n) => {
    try {
      await notificationsApi.read(n.id);
      announceNotificationChange({ type: 'read', ids: [n.id] });
      refreshUnread();
    } catch (e) {
      if (isNotFound(e)) { // dismissed somewhere else: drop it from the list
        announceNotificationChange({ type: 'remove', ids: [n.id] });
        refreshUnread();
      } else notify.error(e);
    }
  };
  const markAll = async () => {
    try {
      await notificationsApi.readAll();
      announceNotificationChange({ type: 'readAll' });
      refreshUnread();
      toast.success('All notifications marked as read');
    } catch (e) { notify.error(e); }
  };
  const dismiss = async (n) => {
    try {
      await notificationsApi.dismiss(n.id);
    } catch (e) {
      // Already dismissed (double click, or another tab): the tile goes away all the same.
      if (!isNotFound(e)) { notify.error(e); return; }
    }
    announceNotificationChange({ type: 'remove', ids: [n.id] });
    if (!n.isRead) refreshUnread();
  };

  const performDelete = async () => {
    if (!confirm || deleting) return;
    setDeleting(true);
    try {
      let count;
      if (confirm.type === 'all') {
        const res = await notificationsApi.clear();
        count = res?.clearedCount ?? 0;
        announceNotificationChange({ type: 'clear' }); setCursor(null);
      } else if (confirm.type === 'day') {
        const res = await notificationsApi.clearByDay(dayStart(confirm.key).toISOString(), dayStart(confirm.key, 1).toISOString());
        announceNotificationChange({ type: 'remove', ids: items.filter((x) => dayKey(x.createdOnUtc) === confirm.key).map((x) => x.id) });
        count = res?.clearedCount ?? 0;
      } else {
        const ids = [...selection.selected];
        const res = await notificationsApi.clearSelected(ids);
        count = res?.clearedCount ?? ids.length;
        announceNotificationChange({ type: 'remove', ids });
      }
      setConfirm(null);
      selection.exit();
      refreshUnread();
      if (confirm.type === 'day') await load(); // the day may hold more than what was loaded
      toast.success(count === 1 ? '1 notification deleted' : `${count} notifications deleted`);
    } catch (e) {
      setConfirm(null);
      notify.error(e);
    } finally {
      setDeleting(false);
    }
  };

  const confirmation = confirm?.type === 'all'
    ? { title: 'Clear all notifications', body: 'All your notifications, including unread ones, will be permanently removed.', keep: 'Keep them', action: 'Clear all' }
    : confirm?.type === 'day'
      ? { title: 'Delete this day?', body: `Every notification from ${dayLabel(confirm.key)}, including unread ones, will be permanently removed.`, keep: 'Cancel', action: 'Delete day' }
      : { title: 'Delete selected notifications?', body: `${selection.count} selected ${selection.count === 1 ? 'notification' : 'notifications'} will be permanently removed.`, keep: 'Cancel', action: 'Delete selected' };

  return (
    <>
      <div className="page-head">
        <h1>Notifications</h1>
        <div className="ntile-actions">
          <button type="button" className="btn" onClick={markAll} disabled={unread === 0}>Mark all as read</button>
          {items.length > 0 && (
            <button type="button" className={`btn ${selection.active ? 'primary' : ''}`} onClick={() => (selection.active ? selection.exit() : selection.enter())}>
              <Icon name={selection.active ? 'x' : 'check'} /><span>{selection.active ? 'Cancel selection' : 'Select'}</span>
            </button>
          )}
          <button type="button" className="btn utility-action danger-action" onClick={() => setConfirm({ type: 'all' })} disabled={items.length === 0}><Icon name="trash" /><span>Clear notifications</span></button>
        </div>
      </div>

      <div className="seg" role="group" aria-label="Filter notifications">
        <button type="button" className={!unreadOnly ? 'active' : ''} aria-pressed={!unreadOnly} onClick={() => setUnreadOnly(false)}>All</button>
        <button type="button" className={unreadOnly ? 'active' : ''} aria-pressed={unreadOnly} onClick={() => setUnreadOnly(true)}>
          Unread{unread > 0 ? ` (${unread})` : ''}
        </button>
      </div>

      {error && <p className="form-error" role="alert">{error}</p>}

      {groups.length ? (
        <div className="notif-feed">
          {groups.map((group) => {
            const ids = group.items.map((n) => n.id);
            return (
              <section className="notif-day" key={group.key}>
                <div className="history-day-head">
                  <div className="history-day-title"><h2>{group.label}</h2><span>{group.items.length} {group.items.length === 1 ? 'notification' : 'notifications'}</span></div>
                  {selection.active ? (
                    <button type="button" className="btn small ghost history-day-delete" onClick={() => selection.setMany(ids, !selection.allSelected(ids))}>
                      <Icon name="check" /><span>{selection.allSelected(ids) ? 'Deselect day' : 'Select day'}</span>
                    </button>
                  ) : (
                    <button type="button" className="btn small danger-action history-day-delete" onClick={() => setConfirm({ type: 'day', key: group.key })} disabled={deleting}>
                      <Icon name="trash" /><span>Delete day</span>
                    </button>
                  )}
                </div>
                <ul className="notif-grid">
                  {group.items.map((n, i) => <Tile key={n.id} n={n} index={Math.min(i, 11)} selection={selection} onRead={markRead} onDismiss={dismiss} />)}
                </ul>
              </section>
            );
          })}
        </div>
      ) : (
        <p className="empty panel">{loading ? 'Loading…' : unreadOnly ? 'You are all caught up.' : 'No notifications yet.'}</p>
      )}

      {cursor && <div className="pager"><button type="button" className="btn" disabled={loading} onClick={() => load(cursor)}>Load more</button></div>}

      {selection.active && items.length > 0 && (
        <SelectionBar label="Notification selection actions" count={selection.count} hint="Tap notifications to select them"
          allSelected={allVisibleSelected} onToggleAll={() => selection.setMany(visibleIds, !allVisibleSelected)} busy={deleting}
          onDelete={() => setConfirm({ type: 'selected' })} />
      )}

      {confirm && (
        <Modal title={confirmation.title} onClose={() => !deleting && setConfirm(null)} narrow>
          <p className="muted">{confirmation.body}</p>
          <div className="modal-actions">
            <button type="button" className="btn ghost" onClick={() => setConfirm(null)} disabled={deleting}>{confirmation.keep}</button>
            <button type="button" className="btn danger" onClick={performDelete} disabled={deleting}>{deleting ? 'Deleting…' : confirmation.action}</button>
          </div>
        </Modal>
      )}
    </>
  );
}
