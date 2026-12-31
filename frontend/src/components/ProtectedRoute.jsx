import { Navigate, useLocation } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

export function ProtectedRoute({ children }) {
  const { isAuthenticated, loading, token, sessionError, retrySession, logout } = useAuth();
  const location = useLocation();

  if (loading) {
    return (
      <div className="loading-screen">
        <span>Loading session...</span>
      </div>
    );
  }

  if (token && !isAuthenticated && sessionError) {
    return (
      <div className="loading-screen">
        <div className="panel" style={{ padding: '20px', maxWidth: '420px', width: '100%' }}>
          <p className="alert alert-error" role="alert" style={{ marginBottom: '14px' }}>
            {sessionError}
          </p>
          <div style={{ display: 'flex', gap: '10px' }}>
            <button type="button" className="btn btn-primary" onClick={retrySession}>
              Retry
            </button>
            <button type="button" className="btn btn-secondary" onClick={logout}>
              Sign in again
            </button>
          </div>
        </div>
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  return children;
}
