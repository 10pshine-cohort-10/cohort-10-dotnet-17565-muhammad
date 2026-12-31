import { useAuth } from '../context/AuthContext';

export function DashboardPage() {
  const { user, isAdmin } = useAuth();

  return (
    <section className="panel" style={{ padding: '22px' }}>
      <h1 style={{ fontSize: '18px', fontWeight: 600, marginBottom: '6px' }}>Dashboard</h1>
      <p style={{ fontSize: '13.5px', color: 'var(--text-secondary)' }}>
        Signed in as <strong>{user?.fullName}</strong> ({isAdmin ? 'Admin — all tasks view' : 'User — personal tasks view'}).
        Task summary counts will appear here once the Task Management API is added.
      </p>
    </section>
  );
}
