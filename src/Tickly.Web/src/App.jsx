import { ToastContainer } from 'react-toastify';
import { BrowserRouter, MemoryRouter, Navigate, Route, Routes } from 'react-router-dom';

// The hosted preview has no real URL bar, so it keeps the route in memory.
const Router = import.meta.env.VITE_ROUTER === 'memory' ? MemoryRouter : BrowserRouter;
import { AuthProvider } from './context/AuthContext';
import { GuestRoute, ProtectedRoute } from './Components/Layout/Guards';
import AppLayout from './Components/Layout/AppLayout';
import Home from './Pages/Home/Home';
import Dashboard from './Pages/Dashboard/Dashboard';
import Todos from './Pages/Todos/Todos';
import Notifications from './Pages/Notifications/Notifications';
import History from './Pages/History/History';
import Profile from './Pages/Profile/Profile';
import Sessions from './Pages/Sessions/Sessions';
import ResetPassword from './Pages/Public/ResetPassword';
import InvalidLink from './Pages/Public/InvalidLink';

function App() {
  return (
    <Router>
      <AuthProvider>
        <Routes>
          <Route path="/" element={<GuestRoute><Home /></GuestRoute>} />

          {/* Email links: the API verifies and redirects here when a link is bad. */}
          <Route path="/invalid-link" element={<InvalidLink />} />
          <Route path="/reset-password/:userId/:tokenId" element={<ResetPassword />} />

          <Route element={<ProtectedRoute />}>
            <Route element={<AppLayout />}>
              <Route path="/dashboard" element={<Dashboard />} />
              <Route path="/todos" element={<Todos />} />
              <Route path="/notifications" element={<Notifications />} />
              <Route path="/history" element={<History />} />
              <Route path="/profile" element={<Profile />} />
              <Route path="/profile/sessions" element={<Sessions />} />
            </Route>
          </Route>

          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </AuthProvider>
      <ToastContainer position="top-right" theme="dark" limit={4} newestOnTop closeOnClick pauseOnHover autoClose={4500} />
    </Router>
  );
}

export default App;
