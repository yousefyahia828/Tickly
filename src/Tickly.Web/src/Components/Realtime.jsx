import { useEffect, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import * as signalR from '@microsoft/signalr';
import { toast } from 'react-toastify';
import { tokenStore } from '../api/client';
import { useAuth } from '../context/AuthContext';
import { useAppData } from '../context/AppDataContext';
import { readNotificationBody } from '../utils';

const buildHub = (url) =>
  new signalR.HubConnectionBuilder()
    .withUrl(url, { accessTokenFactory: () => tokenStore.get() ?? '' })
    .withAutomaticReconnect([0, 2000, 5000, 10000, 20000])
    .configureLogging(signalR.LogLevel.Warning)
    .build();

const TOAST_BY_TYPE = {
  'todo.duesoon': toast.warning,
  'todo.overdue': toast.error,
  'progress.levelup': toast.success,
};

function NotificationToast({ n }) {
  const { todo, text } = readNotificationBody(n);
  return (
    <div className="toast-note">
      <strong>{n.title}</strong>
      {todo ? <span>{todo.title}</span> : text ? <span>{text}</span> : null}
    </div>
  );
}

// Connects both SignalR hubs while the signed-in area is open and turns every
// server message from SIGNALR.md into a UI update plus a toast. Renders nothing.
export default function Realtime() {
  const navigate = useNavigate();
  const { refreshUser } = useAuth();
  const data = useAppData();

  // Keep the newest callbacks in a ref so the connections are created only once.
  const latest = useRef({});
  latest.current = { navigate, refreshUser, ...data };

  useEffect(() => {
    let cancelled = false;
    const timers = [];
    const inApp = buildHub('/hubs/notifications');
    const email = buildHub('/hubs/email-notification');

    inApp.on('notification.created', (n) => {
      const { addNotification, bump, refreshProgress, navigate: go } = latest.current;
      addNotification({ ...n, isRead: false });
      bump();
      if (n.type === 'progress.levelup') refreshProgress();
      (TOAST_BY_TYPE[n.type] ?? toast.info)(<NotificationToast n={n} />, {
        toastId: `n-${n.id}`,
        onClick: () => go('/notifications'),
      });
    });

    email.on('email.verified', () => {
      latest.current.refreshUser().catch(() => {});
      toast.success('Your email is verified', { toastId: 'email-verified' });
    });

    email.on('pending-email.verified', () => {
      latest.current.refreshUser().catch(() => {});
      toast.success('Your email address was changed', { toastId: 'email-changed' });
    });

    // Messages are not replayed, so after a drop we re-fetch what we may have missed.
    const watch = (conn) => {
      conn.onreconnecting(() => toast.warning('Live updates lost. Reconnecting…', { toastId: 'rt-lost', autoClose: false }));
      conn.onreconnected(() => {
        const { refreshUnread, refreshProgress, bump } = latest.current;
        toast.dismiss('rt-lost');
        toast.success('Live updates restored', { toastId: 'rt-ok' });
        refreshUnread(); refreshProgress(); bump();
      });
    };
    watch(inApp); watch(email);

    const start = async (conn, attempt = 0) => {
      try { await conn.start(); }
      catch {
        if (cancelled) return;
        timers.push(setTimeout(() => start(conn, attempt + 1), Math.min(30000, 2000 * 2 ** attempt)));
      }
    };
    start(inApp); start(email);

    return () => {
      cancelled = true;
      timers.forEach(clearTimeout);
      inApp.stop(); email.stop();
    };
  }, []);

  return null;
}
