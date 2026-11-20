import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AuthProvider } from './context/AuthContext';
import { GuestRoute, ProtectedRoute } from './Components/Layout/Guards';
import AppLayout from './Components/Layout/AppLayout';
import Home from './Pages/Home/Home';
import Dashboard from './Pages/Dashboard/Dashboard';
import Todos from './Pages/Todos/Todos';
import Notifications from './Pages/Notifications/Notifications';
import Profile from './Pages/Profile/Profile';
import ResetPassword from './Pages/Public/ResetPassword';
import { VerifyEmail, VerifyEmailChange } from './Pages/Public/LinkResult';

function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route path="/" element={<GuestRoute><Home /></GuestRoute>} />

          {/* Links sent by email. Point the backend's email templates at these paths. */}
          <Route path="/verify-email/:userId/:tokenId" element={<VerifyEmail />} />
          <Route path="/verify-email-change/:userId/:tokenId" element={<VerifyEmailChange />} />
          <Route path="/reset-password/:userId/:tokenId" element={<ResetPassword />} />

          <Route element={<ProtectedRoute />}>
            <Route element={<AppLayout />}>
              <Route path="/dashboard" element={<Dashboard />} />
              <Route path="/todos" element={<Todos />} />
              <Route path="/notifications" element={<Notifications />} />
              <Route path="/profile" element={<Profile />} />
            </Route>
          </Route>

          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  );
}

export default App;
