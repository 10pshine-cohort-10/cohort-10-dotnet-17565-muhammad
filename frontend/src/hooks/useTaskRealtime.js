import { useEffect, useRef } from 'react';
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { useAuth } from '../context/AuthContext';

function resolveHubUrl() {
  const apiBase = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5204/api';
  const origin = apiBase.replace(/\/api\/?$/i, '');
  return `${origin}/hubs/tasks`;
}

export function useTaskRealtime(onEvent) {
  const { token } = useAuth();
  const callbackRef = useRef(onEvent);

  useEffect(() => {
    callbackRef.current = onEvent;
  }, [onEvent]);

  useEffect(() => {
    if (!token) {
      return undefined;
    }

    const connection = new HubConnectionBuilder()
      .withUrl(resolveHubUrl(), {
        accessTokenFactory: () => token,
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('TaskCreated', (task) => callbackRef.current?.('TaskCreated', task));
    connection.on('TaskUpdated', (task) => callbackRef.current?.('TaskUpdated', task));
    connection.on('TaskDeleted', (payload) => callbackRef.current?.('TaskDeleted', payload));

    connection.start().catch(() => {
      // Realtime updates are progressive enhancement; REST operations continue working.
    });

    return () => {
      connection.stop().catch(() => {});
    };
  }, [token]);
}
