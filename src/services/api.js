const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5110/api';
const SESSION_KEY = 'innovationAwardsSession';

async function request(path, options = {}) {
  const headers = new Headers(options.headers || {});
  const session = getSession();

  if (session?.token) {
    headers.set('Authorization', `Bearer ${session.token}`);
  }

  if (options.body && !(options.body instanceof FormData)) {
    headers.set('Content-Type', 'application/json');
  }

  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers,
    body: options.body instanceof FormData ? options.body : options.body ? JSON.stringify(options.body) : undefined,
  });

  if (response.status === 204) {
    return null;
  }

  const contentType = response.headers.get('content-type') || '';
  const data = contentType.includes('application/json') ? await response.json() : await response.text();

  if (!response.ok) {
    const message = Array.isArray(data?.errors)
      ? data.errors.join(' ')
      : data?.message || data || 'Request failed.';
    throw new Error(message);
  }

  return data;
}

export function getSession() {
  const raw = localStorage.getItem(SESSION_KEY);
  if (!raw) return null;

  try {
    return JSON.parse(raw);
  } catch {
    localStorage.removeItem(SESSION_KEY);
    return null;
  }
}

export function saveSession(session) {
  localStorage.setItem(SESSION_KEY, JSON.stringify(session));
}

export function clearSession() {
  localStorage.removeItem(SESSION_KEY);
}

export function getApplicationStorageKey(userId) {
  return `innovationAwardsApplicationId:${userId}`;
}

export const api = {
  register: (payload) => request('/users/register', { method: 'POST', body: payload }),
  login: (payload) => request('/auth/login', { method: 'POST', body: payload }),
  createApplication: (payload) => request('/applications', { method: 'POST', body: payload }),
  savePersonalInfo: (applicationId, payload) =>
    request(`/applications/${applicationId}/personal-info`, { method: 'PUT', body: payload }),
  saveCompanyReach: (applicationId, payload) =>
    request(`/applications/${applicationId}/company-reach`, { method: 'PUT', body: payload }),
  saveCompanyDetails: (applicationId, payload) =>
    request(`/applications/${applicationId}/company-details`, { method: 'PUT', body: payload }),
  uploadFiles: (applicationId, fileType, selectedFiles) => {
    const formData = new FormData();
    selectedFiles.forEach((file) => formData.append('files', file));
    return request(`/applications/${applicationId}/files/${fileType}`, { method: 'POST', body: formData });
  },
  getPreview: (applicationId) => request(`/applications/${applicationId}/preview`),
  submitApplication: (applicationId) => request(`/applications/${applicationId}/submit`, { method: 'POST' }),
};
