import { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { toast } from 'react-toastify';
import { notificationsApi } from '../../api';
import { useAppData } from '../../context/AppDataContext';
import { notify } from '../../notify';
import { typeMeta } from '../../notificationMeta';
import { applyNotificationChange, readNotificationBody, timeAgo } from '../../utils';
import Icon from '../Icon';
import Dropdown from '../ui/Dropdown';

function Panel({ close }) {
  const navigate = useNavigate();
  const { unread, refreshUnread, subscribeNotifications, subscribeNotificationChanges, announceNotificationChange } = useAppData();
  const [items, setItems] = useState(null);

  useEffect(() => {
    notificationsApi.list({ limit: 6 }).then((r) => setItems(r.items)).catch((e) => { notify.error(e); setItems([]); });
  }, []);
  // New pushes show up at the top while the panel is open.
  useEffect(() => subscribeNotifications((n) => {
    setItems((prev) => (prev && !prev.some((x) => x.id === n.id) ? [n, ...prev].slice(0, 6) : prev));
  }), [subscribeNotifications]);
  // Changes made on the notifications page while the panel is open.
  useEffect(() => subscribeNotificationChanges((change) => {
    setItems((prev) => (prev ? applyNotificationChange(prev, change) : prev));
  }), [subscribeNotificationChanges]);

  const openItem = async (n) => {
    close('select');
    if (!n.isRead) {
      try {
        await notificationsApi.read(n.id);
        announceNotificationChange({ type: 'read', ids: [n.id] }); // the notifications page may already be open
        refreshUnread();
      } catch { /* the page shows the state */ }
    }
    navigate('/notifications');
  };
  const readAll = async () => {
    try {
      await notificationsApi.readAll();
      announceNotificationChange({ type: 'readAll' });
      refreshUnread();
      toast.success('All notifications marked as read');
    } catch (e) { notify.error(e); }
  };

  return (
    <div className="nm">
      <header className="nm-head">
        <strong>Notifications</strong>
        <button type="button" className="link-btn" disabled={unread === 0} onClick={readAll}>Mark all read</button>
      </header>
      <ul className="nm-list">
        {items === null && [0, 1, 2].map((i) => <li key={i} className="nm-skel" aria-hidden="true" />)}
        {items?.length === 0 && <li className="nm-empty">You are all caught up.</li>}
        {items?.map((n) => {
          const meta = typeMeta(n.type);
          const { todo, text } = readNotificationBody(n);
          return (
            <li key={n.id} className={`nm-item tone-${meta.tone} ${n.isRead ? '' : 'unread'}`}>
              <button type="button" onClick={() => openItem(n)}>
                <span className="nm-icon"><Icon name={meta.icon} /></span>
                <span className="nm-text">
                  <strong>{n.title}</strong>
                  <span>{todo ? todo.title : text}</span>
                </span>
                <time>{timeAgo(n.createdOnUtc)}</time>
              </button>
            </li>
          );
        })}
      </ul>
      <button type="button" className="nm-foot" onClick={() => { close('select'); navigate('/notifications'); }}>
        View all notifications <Icon name="arrow" />
      </button>
    </div>
  );
}

export default function NotificationsMenu() {
  const { unread } = useAppData();
  const [ring, setRing] = useState(false);
  const prev = useRef(unread);

  // Shake the bell when something new arrives.
  useEffect(() => {
    if (unread > prev.current) {
      prev.current = unread;
      setRing(true);
      const t = setTimeout(() => setRing(false), 1100);
      return () => clearTimeout(t);
    }
    prev.current = unread;
    return undefined;
  }, [unread]);

  return (
    <Dropdown align="start" width={340} panelClassName="nm-panel" triggerClassName={`bell-btn ${ring ? 'ring' : ''}`}
      ariaLabel={`Notifications${unread ? `, ${unread} unread` : ''}`}
      trigger={<><Icon name="bell" />{unread > 0 && <span key={unread} className="badge">{unread > 99 ? '99+' : unread}</span>}</>}>
      {(close) => <Panel close={close} />}
    </Dropdown>
  );
}
