import { useEffect, useLayoutEffect, useRef } from 'react';
import { NavLink, Outlet, useLocation } from 'react-router-dom';
import { AppDataProvider, useAppData } from '../../context/AppDataContext';
import CountUp from '../CountUp';
import Realtime from '../Realtime';
import NotificationsMenu from './NotificationsMenu';
import { PomodoroProvider } from '../../context/PomodoroContext';
import FocusBar from '../Pomodoro/FocusBar';
import UserMenu from './UserMenu';

function Header() {
  const { progress, lastDelta } = useAppData();
  const ref = useRef(null);
  // The header is fixed, so publish its height and let the page reserve exactly that space.
  useLayoutEffect(() => {
    const el = ref.current;
    const set = () => document.documentElement.style.setProperty('--topbar-h', `${el.offsetHeight}px`);
    set();
    const ro = new ResizeObserver(set);
    ro.observe(el);
    return () => ro.disconnect();
  }, []);
  return (
    <header className="topbar" ref={ref}>
      <NavLink to="/dashboard" className="brand">Tickly</NavLink>
      <NotificationsMenu />
      <nav className="nav">
        <NavLink to="/dashboard">Dashboard</NavLink>
        <NavLink to="/todos">Todos</NavLink>
        <NavLink to="/history">History</NavLink>
      </nav>
      <div className="topbar-right">
        <FocusBar />
        {progress && (
          <span className="level-pill" title={`${progress.points} points`}>
            Level <CountUp value={progress.level} duration={500} /> · <CountUp value={progress.points} duration={600} /> pts
            {lastDelta && <span key={lastDelta.id} className={`delta ${lastDelta.value < 0 ? 'neg' : 'pos'}`}>{lastDelta.value > 0 ? '+' : '−'}{Math.abs(lastDelta.value)}</span>}
          </span>
        )}
        <UserMenu />
      </div>
    </header>
  );
}

// Soft glow under the cursor on tiles and panels.
const spotlight = (e) => {
  const el = e.target.closest?.('.tile, .ntile, .panel');
  if (!el) return;
  const r = el.getBoundingClientRect();
  el.style.setProperty('--mx', `${e.clientX - r.left}px`);
  el.style.setProperty('--my', `${e.clientY - r.top}px`);
};

export default function AppLayout() {
  const { pathname } = useLocation();
  // Signed-in pages use the "lit" background of the lamp theme.
  useEffect(() => { document.body.setAttribute('data-on', 'true'); }, []);
  return (
    <AppDataProvider>
      <PomodoroProvider>
      <Realtime />
      <div className="aurora" aria-hidden="true"><i /><i /></div>
      <div className="app-shell" onPointerMove={spotlight}>
        <Header />
        <main className="page" key={pathname}><Outlet /></main>
      </div>
      </PomodoroProvider>
    </AppDataProvider>
  );
}
