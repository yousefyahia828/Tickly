import { useEffect, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import * as signalR from '@microsoft/signalr';
import { toast } from 'react-toastify';
import { MOCK, refreshAccessToken, tokenStore } from '../api/client';
import { mockEvents, pushDemoNotification } from '../api/mock';
import { useAuth } from '../context/AuthContext';
import { useAppData } from '../context/AppDataContext';
import { confettiRain } from '../effects';
import { readNotificationBody } from '../utils';
import { serverNow } from '../serverClock';

// The access token lives 15 minutes and is normally refreshed only after a 401, but a hub connection never
// makes a normal request. So read the expiry from the JWT and refresh ahead of time for every (re)connect.
const REFRESH_MARGIN_MS = 30_000;
const tokenExpiresInMs = (token) => {
  try {
    const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
    return payload.exp * 1000 - serverNow(); // the token's exp is the server's time, so compare it with the server clock
  } catch {
    return 0;
  }
};
const freshToken = async () => {
  const current = tokenStore.get();
  if (current && tokenExpiresInMs(current) > REFRESH_MARGIN_MS) return current;
  try { return await refreshAccessToken(); } catch { return current ?? ''; }
};

// Never give up: quick retries first, then every 30 s until the connection is back.
const RETRY_DELAYS_MS = [0, 2000, 5000, 10000];
const retryPolicy = {
  nextRetryDelayInMilliseconds: ({ previousRetryCount }) => RETRY_DELAYS_MS[previousRetryCount] ?? 30000,
};

// While a hub is down the unread badge is re-fetched this often instead of waiting for the 2 minute safety net.
const FALLBACK_POLL_MS = 15_000;

const buildHub = (url) =>
  new signalR.HubConnectionBuilder()
    .withUrl(url, { accessTokenFactory: freshToken })
    .withAutomaticReconnect(retryPolicy)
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
    const onCreated = (n) => {
      const { addNotification, bump, refreshProgress, navigate: go } = latest.current;
      addNotification({ ...n, isRead: false });
      bump();
      if (n.type === 'progress.levelup') { refreshProgress(); confettiRain(); }
      (TOAST_BY_TYPE[n.type] ?? toast.info)(<NotificationToast n={n} />, {
        toastId: `n-${n.id}`,
        onClick: () => go('/notifications'),
      });
    };
    const onProgress = ({ points, level, difference }) => {
      const { applyProgress, progress: current } = latest.current;
      const leveledUp = current && level > current.level;
      applyProgress({ points, level, difference });
      if (difference) {
        (difference > 0 ? toast.success : toast.warning)(`${difference > 0 ? '+' : '−'}${Math.abs(difference)} points`, { toastId: `pts-${Date.now()}` });
      }
      if (leveledUp) confettiRain();
    };
    // The API checks the email_verified claim inside the access token, and this tab still holds the old one
    // (issued while the email was unverified). Get a fresh token first, otherwise every todo/progress request
    // keeps answering 403 "You are not allowed to do that" until the next sign-in.
    const onEmailVerified = async () => {
      try { await refreshAccessToken(); } catch { /* the interceptor retries on the next 401 */ }
      const { refreshUser, refreshProgress, bump } = latest.current;
      await refreshUser().catch(() => {});
      refreshProgress();
      bump(); // pages that load their own data (dashboard, todos) fetch again and drop the stale error
      toast.success('Your email is verified', { toastId: 'email-verified' });
    };
    const onEmailChanged = () => {
      latest.current.refreshUser().catch(() => {});
      toast.success('Your email address was changed', { toastId: 'email-changed' });
    };

    // Demo mode: the fake API emits the same messages locally instead of using SignalR.
    if (MOCK) {
      const created = (e) => onCreated(e.detail);
      mockEvents.addEventListener('notification.created', created);
      const progressed = (e) => onProgress(e.detail);
      mockEvents.addEventListener('progress.changed', progressed);
      mockEvents.addEventListener('email.verified', onEmailVerified);
      mockEvents.addEventListener('pending-email.verified', onEmailChanged);
      const demoPush = setTimeout(pushDemoNotification, 12000);
      return () => {
        clearTimeout(demoPush);
        mockEvents.removeEventListener('notification.created', created);
        mockEvents.removeEventListener('progress.changed', progressed);
        mockEvents.removeEventListener('email.verified', onEmailVerified);
        mockEvents.removeEventListener('pending-email.verified', onEmailChanged);
      };
    }

    const inApp = buildHub('/hubs/notifications');
    const email = buildHub('/hubs/email-notification');
    const progressHub = buildHub('/hubs/progress');
    progressHub.on('progress.changed', onProgress);
    inApp.on('notification.created', onCreated);
    email.on('email.verified', onEmailVerified);
    email.on('pending-email.verified', onEmailChanged);

    // Messages are not replayed, so after a drop we re-fetch what we may have missed.
    // Connection status is intentionally silent: no toast on lost / restored.
    const watch = (conn) => {
      conn.onreconnected(() => {
        const { refreshUnread, refreshProgress, bump } = latest.current;
        refreshUnread(); refreshProgress(); bump();
      });
    };
    watch(inApp); watch(email); watch(progressHub);

    const start = async (conn, attempt = 0) => {
      try { await conn.start(); }
      catch {
        if (cancelled) return;
        timers.push(setTimeout(() => start(conn, attempt + 1), Math.min(30000, 2000 * 2 ** attempt)));
      }
    };
    start(inApp); start(email); start(progressHub);

    // Live pushes are not replayed, so while any hub is not connected keep the unread count fresh by polling.
    const hubs = [inApp, email, progressHub];
    const fallbackPoll = setInterval(() => {
      if (hubs.some((h) => h.state !== signalR.HubConnectionState.Connected)) latest.current.refreshUnread();
    }, FALLBACK_POLL_MS);

    return () => {
      cancelled = true;
      clearInterval(fallbackPoll);
      timers.forEach(clearTimeout);
      inApp.stop(); email.stop(); progressHub.stop();
    };
  }, []);

  return null;
}
