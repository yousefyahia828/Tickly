import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { toast } from 'react-toastify';
import { notificationsApi } from '../../api';
import { errorMessage } from '../../api/client';
import { notify } from '../../notify';
import { useAppData } from '../../context/AppDataContext';
import Icon from '../../Components/Icon';
import Modal from '../../Components/Modal';
import { typeMeta } from '../../notificationMeta';
import { dueText, readNotificationBody, timeAgo } from '../../utils';

const LIMIT = 20;
function Tile({ n, onRead, onDismiss, index }) {
  const meta = typeMeta(n.type);
  const { todo, text } = readNotificationBody(n);
  return (
    <li className={`ntile tone-${meta.tone} ${n.isRead ? 'is-read' : 'unread'}`} style={{ '--i': index }}>
      <div className="ntile-top">
        <span className="ntile-icon"><Icon name={meta.icon} /></span>
        <span className="ntile-label">{meta.label}</span>
        {!n.isRead && <span className="ntile-dot" role="img" aria-label="Unread" />}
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
        <span className="ntile-actions">
          {todo && <Link className="text-link" to={`/todos?searchTerms=${encodeURIComponent(todo.title)}`}>Open</Link>}
          {!n.isRead && <button type="button" className="btn small" onClick={() => onRead(n)}>Mark read</button>}
          <button type="button" className="icon-btn danger" aria-label="Dismiss notification" title="Dismiss" onClick={() => onDismiss(n)}><Icon name="x" /></button>
        </span>
      </div>
    </li>
  );
}

export default function Notifications() {
  const { unread, refreshUnread, subscribeNotifications, version } = useAppData();
  const [items, setItems] = useState([]);
  const [cursor, setCursor] = useState(null);
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [confirmClear, setConfirmClear] = useState(false);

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

  const markRead = async (n) => {
    try {
      await notificationsApi.read(n.id);
      setItems((prev) => prev.map((x) => (x.id === n.id ? { ...x, isRead: true } : x)));
      refreshUnread();
    } catch (e) { notify.error(e); }
  };
  const markAll = async () => {
    try {
      await notificationsApi.readAll();
      setItems((prev) => prev.map((x) => ({ ...x, isRead: true })));
      refreshUnread();
      toast.success('All notifications marked as read');
    } catch (e) { notify.error(e); }
  };
  const dismiss = async (n) => {
    try {
      await notificationsApi.dismiss(n.id);
      setItems((prev) => prev.filter((x) => x.id !== n.id));
      if (!n.isRead) refreshUnread();
    } catch (e) { notify.error(e); }
  };
  const clearAll = async () => {
    try {
      const res = await notificationsApi.clear();
      setItems([]); setCursor(null); setConfirmClear(false);
      refreshUnread();
      toast.success(res?.clearedCount === 1 ? '1 notification cleared' : `${res?.clearedCount ?? 0} notifications cleared`);
    } catch (e) { setConfirmClear(false); notify.error(e); }
  };

  return (
    <>
      <div className="page-head">
        <h1>Notifications</h1>
        <div className="ntile-actions">
          <button type="button" className="btn" onClick={markAll} disabled={unread === 0}>Mark all as read</button>
          <button type="button" className="btn utility-action danger-action" onClick={() => setConfirmClear(true)} disabled={items.length === 0}><Icon name="trash" /><span>Clear notifications</span></button>
        </div>
      </div>

      <div className="seg" role="group" aria-label="Filter notifications">
        <button type="button" className={!unreadOnly ? 'active' : ''} aria-pressed={!unreadOnly} onClick={() => setUnreadOnly(false)}>All</button>
        <button type="button" className={unreadOnly ? 'active' : ''} aria-pressed={unreadOnly} onClick={() => setUnreadOnly(true)}>
          Unread{unread > 0 ? ` (${unread})` : ''}
        </button>
      </div>

      {error && <p className="form-error" role="alert">{error}</p>}

      {items.length ? (
        <ul className="notif-grid">{items.map((n, i) => <Tile key={n.id} n={n} index={Math.min(i, 11)} onRead={markRead} onDismiss={dismiss} />)}</ul>
      ) : (
        <p className="empty panel">{loading ? 'Loading…' : unreadOnly ? 'You are all caught up.' : 'No notifications yet.'}</p>
      )}

      {cursor && <div className="pager"><button type="button" className="btn" disabled={loading} onClick={() => load(cursor)}>Load more</button></div>}

      {confirmClear && (
        <Modal title="Clear all notifications" onClose={() => setConfirmClear(false)} narrow>
          <p className="muted">All your notifications, including unread ones, will be permanently removed.</p>
          <div className="modal-actions">
            <button type="button" className="btn ghost" onClick={() => setConfirmClear(false)}>Keep them</button>
            <button type="button" className="btn danger" onClick={clearAll}>Clear all</button>
          </div>
        </Modal>
      )}
    </>
  );
}
