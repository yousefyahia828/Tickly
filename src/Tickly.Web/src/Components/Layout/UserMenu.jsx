import { useNavigate } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import { useAppData } from '../../context/AppDataContext';
import Icon from '../Icon';
import Menu from '../ui/Menu';

export default function UserMenu() {
  const { user, logout } = useAuth();
  const { unread } = useAppData();
  const navigate = useNavigate();
  const initials = `${user.firstName?.[0] ?? ''}${user.lastName?.[0] ?? ''}`.toUpperCase() || '?';

  const header = (
    <div className="menu-head">
      <span className="avatar big">{initials}</span>
      <div>
        <strong>{user.fullName}</strong>
        <span>{user.email}</span>
        <em className={`chip ${user.emailVerified ? 'status-completed' : 'status-overdue'}`}>{user.emailVerified ? 'Verified' : 'Not verified'}</em>
      </div>
    </div>
  );

  return (
    <Menu align="end" width={250} ariaLabel="Account menu" triggerClassName="user-trigger" header={header}
      trigger={<><span className="avatar">{initials}</span><span className="user-name">{user.firstName}</span><Icon name="chevron" className="chevron" /></>}
      items={[
        { label: 'Profile', icon: 'user', onClick: () => navigate('/profile') },
        { label: 'Devices', icon: 'devices', onClick: () => navigate('/profile/sessions') },
        { label: 'Notifications', icon: 'bell', badge: unread || null, onClick: () => navigate('/notifications') },
        { divider: true },
        { label: 'Sign out', icon: 'logout', danger: true, onClick: logout },
      ]} />
  );
}
