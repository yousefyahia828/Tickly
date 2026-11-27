import { useEffect } from 'react';
import { NavLink, Outlet } from 'react-router-dom';
import { AppDataProvider, useAppData } from '../../context/AppDataContext';
import Realtime from '../Realtime';
import Icon from '../Icon';

function Header() {
  const { progress, unread } = useAppData();
  return (
    <header className="topbar">
      <NavLink to="/dashboard" className="brand">Tickly</NavLink>
      <nav className="nav">
        <NavLink to="/dashboard">Dashboard</NavLink>
        <NavLink to="/todos">Todos</NavLink>
        <NavLink to="/notifications" className="nav-bell" aria-label={`Notifications${unread ? `, ${unread} unread` : ''}`}>
          <Icon name="bell" />
          {unread > 0 && <span className="badge">{unread > 99 ? '99+' : unread}</span>}
        </NavLink>
        <NavLink to="/profile">Profile</NavLink>
      </nav>
      {progress && <span className="level-pill" title={`${progress.points} points`}>Level {progress.level} · {progress.points} pts</span>}
    </header>
  );
}

export default function AppLayout() {
  // Signed-in pages use the "lit" background of the lamp theme.
  useEffect(() => { document.body.setAttribute('data-on', 'true'); }, []);
  return (
    <AppDataProvider>
      <Realtime />
      <div className="app-shell">
        <Header />
        <main className="page"><Outlet /></main>
      </div>
    </AppDataProvider>
  );
}
