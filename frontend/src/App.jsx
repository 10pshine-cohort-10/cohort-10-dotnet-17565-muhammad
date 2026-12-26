import { useEffect, useState } from 'react';
import apiClient from './api/client';
import './App.css';

function App() {
  const [apiStatus, setApiStatus] = useState({
    checked: false,
    healthy: false,
  });

  useEffect(() => {
    let active = true;

    apiClient
      .get('/health')
      .then((res) => {
        if (!active) return;
        const ok = res.data?.status === 'Healthy' && res.data?.database === 'Connected';
        setApiStatus({ checked: true, healthy: ok });
      })
      .catch(() => {
        if (!active) return;
        setApiStatus({ checked: true, healthy: false });
      });

    return () => {
      active = false;
    };
  }, []);

  return (
    <div className="app-shell">
      <header className="app-header">
        <div className="app-header-inner">
          <div className="app-brand">
            <span className="app-brand-mark" aria-hidden="true">
              TM
            </span>
            <span className="app-brand-title">Task Management</span>
          </div>

          <div className="api-pill" title="Backend API and SQL Server status">
            <span
              className={`status-dot ${
                !apiStatus.checked
                  ? 'dot-pending'
                  : apiStatus.healthy
                    ? 'dot-online'
                    : 'dot-offline'
              }`}
            />
            <span>
              {!apiStatus.checked
                ? 'Connecting...'
                : apiStatus.healthy
                  ? 'API Connected'
                  : 'API Offline'}
            </span>
          </div>
        </div>
      </header>

      <main className="app-main">
        <section className="panel empty-workspace">
          <h1>Task Management</h1>
          <p>
            Application shell is configured and connected to the ASP.NET Core backend. Sign in,
            dashboard, and task views will be mounted here.
          </p>
        </section>
      </main>
    </div>
  );
}

export default App;
