import axios from 'axios';

export const AUTH_TOKEN_KEY = 'tm_auth_token';
export const UNAUTHORIZED_EVENT = 'auth:unauthorized';

const apiBaseUrl = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5204/api';

let currentSessionId = 0;
let activeSessionToken = localStorage.getItem(AUTH_TOKEN_KEY);

export function bindClientSession(token) {
  currentSessionId += 1;
  activeSessionToken = token || null;
  return currentSessionId;
}

export function getClientSessionId() {
  return currentSessionId;
}

const apiClient = axios.create({
  baseURL: apiBaseUrl,
  headers: {
    'Content-Type': 'application/json',
  },
  timeout: 15000,
});

apiClient.interceptors.request.use((config) => {
  config._sessionId = currentSessionId;
  config._requestToken = activeSessionToken;

  if (activeSessionToken) {
    config.headers.Authorization = `Bearer ${activeSessionToken}`;
  }
  return config;
});

apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    const status = error?.response?.status;
    const requestUrl = error?.config?.url ?? '';
    const isAuthEndpoint = requestUrl.includes('/auth/login') || requestUrl.includes('/auth/register');

    const matchesCurrentSession =
      error?.config?._sessionId === currentSessionId &&
      Boolean(error?.config?._requestToken) &&
      error?.config?._requestToken === activeSessionToken;

    if (status === 401 && !isAuthEndpoint && matchesCurrentSession) {
      bindClientSession(null);
      localStorage.removeItem(AUTH_TOKEN_KEY);
      globalThis.dispatchEvent(
        new CustomEvent(UNAUTHORIZED_EVENT, {
          detail: { sessionId: error.config._sessionId },
        }),
      );
    }

    return Promise.reject(error);
  },
);

export function extractApiError(error, fallback = 'Something went wrong. Please try again.') {
  const data = error?.response?.data;
  if (!data) {
    return error?.message || fallback;
  }

  if (typeof data.message === 'string' && data.message.trim().length > 0) {
    return data.message;
  }

  if (data.errors && typeof data.errors === 'object') {
    const firstFieldErrors = Object.values(data.errors).flat();
    if (firstFieldErrors.length > 0 && typeof firstFieldErrors[0] === 'string') {
      return firstFieldErrors[0];
    }
  }

  if (typeof data.title === 'string' && data.title.trim().length > 0) {
    return data.title;
  }

  return fallback;
}

export default apiClient;
