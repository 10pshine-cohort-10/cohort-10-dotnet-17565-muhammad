import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { getAllUsers, updateUserRole } from '../api/authApi';
import { extractApiError } from '../api/client';
import { useAuth } from '../context/AuthContext';
import './ProfilePage.css';

function formatDate(isoString) {
  if (!isoString) {
    return '—';
  }
  return new Date(isoString).toLocaleDateString(undefined, {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
  });
}

export function ProfilePage() {
  const { user, isAdmin, logout, refreshUser, syncCurrentUser } = useAuth();
  const navigate = useNavigate();

  const [profileError, setProfileError] = useState('');
  const [users, setUsers] = useState(null);
  const [roleFeedback, setRoleFeedback] = useState({ type: '', message: '' });
  const [pendingUserIds, setPendingUserIds] = useState(() => new Set());

  useEffect(() => {
    let active = true;

    refreshUser().catch((err) => {
      if (active) {
        setProfileError(extractApiError(err, 'Unable to load latest profile details.'));
      }
    });

    return () => {
      active = false;
    };
  }, [refreshUser]);

  useEffect(() => {
    if (!isAdmin) {
      return undefined;
    }

    let active = true;

    getAllUsers()
      .then((list) => {
        if (active) {
          setUsers(list);
        }
      })
      .catch((err) => {
        if (active) {
          setUsers([]);
          setRoleFeedback({
            type: 'error',
            message: extractApiError(err, 'Unable to load users list.'),
          });
        }
      });

    return () => {
      active = false;
    };
  }, [isAdmin]);

  const handleLogout = () => {
    logout();
    navigate('/login', { replace: true });
  };

  const handleRoleChange = async (targetUser, newRole) => {
    if (targetUser.role === newRole) {
      return;
    }

    setPendingUserIds((prev) => {
      const next = new Set(prev);
      next.add(targetUser.id);
      return next;
    });
    setRoleFeedback({ type: '', message: '' });

    try {
      const updated = await updateUserRole(targetUser.id, newRole);
      setUsers((prev) => (prev ? prev.map((item) => (item.id === updated.id ? updated : item)) : prev));

      if (updated.id === user?.id) {
        syncCurrentUser(updated);
      }

      setRoleFeedback({
        type: 'success',
        message: `Updated ${updated.fullName} to ${updated.role}.`,
      });
    } catch (err) {
      setRoleFeedback({
        type: 'error',
        message: extractApiError(err, 'Failed to update user role.'),
      });
    } finally {
      setPendingUserIds((prev) => {
        const next = new Set(prev);
        next.delete(targetUser.id);
        return next;
      });
    }
  };

  return (
    <div className="profile-page">
      <div className="page-header">
        <div>
          <h1>User Profile</h1>
          <p className="page-subtitle">Account information and session controls.</p>
        </div>
        <button type="button" className="btn btn-danger" onClick={handleLogout}>
          Log out
        </button>
      </div>

      {profileError && (
        <div className="alert alert-error" role="alert">
          {profileError}
        </div>
      )}

      <section className="panel">
        <div className="panel-header">
          <h2 className="panel-title">Account Details</h2>
        </div>

        <dl className="profile-grid">
          <div className="profile-row">
            <dt>Full Name</dt>
            <dd>{user?.fullName ?? '—'}</dd>
          </div>
          <div className="profile-row">
            <dt>Email</dt>
            <dd className="mono">{user?.email ?? '—'}</dd>
          </div>
          <div className="profile-row">
            <dt>Role</dt>
            <dd>
              <span
                className={`status-tag ${
                  isAdmin ? 'status-tag--info' : 'status-tag--neutral'
                }`}
              >
                {user?.role ?? '—'}
              </span>
            </dd>
          </div>
          <div className="profile-row">
            <dt>Member Since</dt>
            <dd className="tabular">{formatDate(user?.createdAt)}</dd>
          </div>
        </dl>
      </section>

      {isAdmin && (
        <section className="panel">
          <div className="panel-header">
            <h2 className="panel-title">User Roles</h2>
            <span className="panel-meta tabular">{users ? `${users.length} users` : 'Loading...'}</span>
          </div>

          {roleFeedback.message && (
            <div className="panel-alert-wrap">
              <div
                className={`alert ${
                  roleFeedback.type === 'error' ? 'alert-error' : 'alert-success'
                }`}
                role="status"
              >
                {roleFeedback.message}
              </div>
            </div>
          )}

          {users === null ? (
            <div className="panel-empty">Loading users...</div>
          ) : (
            <table className="data-table">
              <thead>
                <tr>
                  <th>Name</th>
                  <th>Email</th>
                  <th>Role</th>
                  <th>Joined</th>
                </tr>
              </thead>
              <tbody>
                {users.map((member) => (
                  <tr key={member.id}>
                    <td className="cell-strong">{member.fullName}</td>
                    <td className="mono cell-muted">{member.email}</td>
                    <td>
                      <select
                        aria-label={`Role for ${member.fullName}`}
                        className="role-select"
                        value={member.role}
                        disabled={pendingUserIds.has(member.id)}
                        onChange={(e) => handleRoleChange(member, e.target.value)}
                      >
                        <option value="User">User</option>
                        <option value="Admin">Admin</option>
                      </select>
                    </td>
                    <td className="tabular cell-muted">{formatDate(member.createdAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </section>
      )}
    </div>
  );
}
