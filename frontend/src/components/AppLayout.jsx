import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import './AppLayout.css';

export function AppLayout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  const handleLogout = () => {
    logout();
    navigate('/login', { replace: true });
  };

  const getNavClass = ({ isActive }) => (isActive ? 'top-nav-link top-nav-link--active' : 'top-nav-link');

  return (
    <div className="app-shell">
      <header className="app-header">
        <div className="app-header-inner">
          <div className="header-left">
            <NavLink to="/dashboard" className="app-brand">
              <span className="app-brand-mark" aria-hidden="true">
                TM
              </span>
              <span className="app-brand-title">Task Management</span>
            </NavLink>

            <nav className="top-nav" aria-label="Main navigation">
              <NavLink to="/dashboard" className={getNavClass}>
                Dashboard
              </NavLink>
              <NavLink to="/tasks" className={getNavClass}>
                Tasks
              </NavLink>
              <NavLink to="/profile" className={getNavClass}>
                Profile
              </NavLink>
            </nav>
          </div>

          <div className="header-right">
            <span className="header-user">
              <span className="header-user-name">{user?.fullName}</span>
              <span
                className={`status-tag ${
                  user?.role === 'Admin' ? 'status-tag--info' : 'status-tag--neutral'
                }`}
              >
                {user?.role}
              </span>
            </span>
            <button type="button" className="btn btn-secondary" onClick={handleLogout}>
              Log out
            </button>
          </div>
        </div>
      </header>

      <main className="app-main">
        <Outlet />
      </main>
    </div>
  );
}
