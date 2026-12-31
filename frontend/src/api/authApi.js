import apiClient from './client';

export async function registerUser({ fullName, email, password }) {
  const response = await apiClient.post('/auth/register', { fullName, email, password });
  return response.data;
}

export async function loginUser({ email, password }) {
  const response = await apiClient.post('/auth/login', { email, password });
  return response.data;
}

export async function getCurrentUser() {
  const response = await apiClient.get('/users/me');
  return response.data;
}

export async function getAllUsers() {
  const response = await apiClient.get('/users');
  return response.data;
}

export async function updateUserRole(userId, role) {
  const response = await apiClient.patch(`/users/${userId}/role`, { role });
  return response.data;
}
