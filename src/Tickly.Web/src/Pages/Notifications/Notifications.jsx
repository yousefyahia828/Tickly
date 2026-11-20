import { useCallback, useEffect, useState } from 'react';
import { notificationsApi } from '../../api';
import { errorMessage } from '../../api/client';
import { useAppData } from '../../context/AppDataContext';
import { timeAgo } from '../../utils';

const LIMIT = 20;

export default function Notifications() {
  const { unread, refreshUnread } = useAppData();
  const [items, setItems] = useState([]);
  const [cursor, setCursor] = useState(null);
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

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
  useEffect(() => { load(); }, [load]);

  const markRead = async (n) => {
    if (n.isRead) return;
    try {
      await notificationsApi.read(n.id);
      setItems((prev) => prev.map((x) => (x.id === n.id ? { ...x, isRead: true } : x)));
      refreshUnread();
    } catch (e) { setError(errorMessage(e)); }
  };
  const markAll = async () => {
    try {
      await notificationsApi.readAll();
      setItems((prev) => prev.map((x) => ({ ...x, isRead: true })));
      refreshUnread();
    } catch (e) { setError(errorMessage(e)); }
  };

  return (
    <>
      <div className="page-head">
        <h1>Notifications</h1>
        <button type="button" className="btn" onClick={markAll} disabled={unread === 0}>Mark all as read</button>
      </div>
      <label className="check-row"><input type="checkbox" checked={unreadOnly} onChange={(e) => setUnreadOnly(e.target.checked)} /><span>Show unread only</span></label>
      {error && <p className="form-error" role="alert">{error}</p>}

      <section className="panel">
        {items.length ? (
          <ul className="notif-list">
            {items.map((n) => (
              <li key={n.id} className={n.isRead ? '' : 'unread'}>
                <button type="button" onClick={() => markRead(n)} aria-label={n.isRead ? n.title : `${n.title}, mark as read`}>
                  <span className="dot" aria-hidden="true" />
                  <span className="notif-body">
                    <strong>{n.title}</strong>
                    {n.body ? <span className="muted">{n.body}</span> : null}
                  </span>
                  <time className="muted">{timeAgo(n.createdOnUtc)}</time>
                </button>
              </li>
            ))}
          </ul>
        ) : <p className="empty">{loading ? 'Loading…' : unreadOnly ? 'No unread notifications.' : 'No notifications yet.'}</p>}
      </section>

      {cursor && <div className="pager"><button type="button" className="btn" disabled={loading} onClick={() => load(cursor)}>Load more</button></div>}
    </>
  );
}
