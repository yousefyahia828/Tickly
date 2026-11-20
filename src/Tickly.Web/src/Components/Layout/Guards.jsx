import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';

export function ProtectedRoute() {
  const { user, ready } = useAuth();
  if (!ready) return <div className="boot" aria-busy="true" />;
  return user ? <Outlet /> : <Navigate to="/" replace />;
}

export function GuestRoute({ children }) {
  const { user, ready } = useAuth();
  if (!ready) return <div className="boot" aria-busy="true" />;
  return user ? <Navigate to="/dashboard" replace /> : children;
}
