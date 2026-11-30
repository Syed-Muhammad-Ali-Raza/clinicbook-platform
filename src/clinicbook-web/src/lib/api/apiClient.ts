import axios, { type AxiosError, type AxiosInstance, type InternalAxiosRequestConfig } from 'axios';

import type { ProblemDetails } from './types';

export const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? '/api/v1';

const CSRF_COOKIE_NAME = 'cb_csrf';
const CSRF_HEADER_NAME = 'X-CSRF-TOKEN';
const SAFE_METHODS = new Set(['get', 'head', 'options', 'trace']);

interface RetryableRequestConfig extends InternalAxiosRequestConfig {
  _retry?: boolean;
}

let csrfRequest: Promise<string> | null = null;

function readCookie(name: string): string | null {
  if (typeof document === 'undefined') {
    return null;
  }

  const prefix = `${encodeURIComponent(name)}=`;
  const cookie = document.cookie.split('; ').find((value) => value.startsWith(prefix));
  return cookie ? decodeURIComponent(cookie.slice(prefix.length)) : null;
}

async function requestCsrfToken(): Promise<string> {
  const response = await fetch(`${API_BASE_URL}/auth/csrf`, {
    credentials: 'include',
    headers: { Accept: 'application/json' }
  });
  if (!response.ok) {
    throw new Error('Could not initialize the security token. Please refresh the page.');
  }

  const token = readCookie(CSRF_COOKIE_NAME);
  if (!token) {
    throw new Error('Security token cookie was not set. Check that cookies are enabled.');
  }

  return token;
}

/** Ensures the double-submit CSRF cookie exists and returns its value. */
export async function ensureCsrfToken(): Promise<string> {
  const existing = readCookie(CSRF_COOKIE_NAME);
  if (existing) {
    return existing;
  }

  if (!csrfRequest) {
    csrfRequest = requestCsrfToken().finally(() => {
      csrfRequest = null;
    });
  }

  return csrfRequest;
}

export const apiClient: AxiosInstance = axios.create({
  baseURL: API_BASE_URL,
  withCredentials: true,
  headers: { Accept: 'application/json' }
});

apiClient.interceptors.request.use(async (config) => {
  const method = (config.method ?? 'get').toLowerCase();
  if (!SAFE_METHODS.has(method)) {
    const token = await ensureCsrfToken();
    config.headers.set(CSRF_HEADER_NAME, token);
  }

  return config;
});

apiClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError<ProblemDetails>) => {
    const config = error.config as RetryableRequestConfig | undefined;
    const url = config?.url ?? '';
    const isAuthEndpoint = url.startsWith('/auth/') || url.includes('/auth/');

    if (error.response?.status === 401 && config && !config._retry && !isAuthEndpoint) {
      config._retry = true;
      try {
        await apiClient.post('/auth/refresh');
        return await apiClient.request(config);
      } catch {
        window.dispatchEvent(new CustomEvent('clinicbook:unauthenticated'));
      }
    }

    return Promise.reject(error);
  }
);

/** Converts transport/API errors into a user-safe message. */
export function getErrorMessage(error: unknown): string {
  if (axios.isAxiosError<ProblemDetails>(error)) {
    const problem = error.response?.data;
    const firstFieldError = problem?.errors ? Object.values(problem.errors)[0]?.[0] : undefined;
    return (
      firstFieldError ??
      problem?.detail ??
      problem?.title ??
      error.message ??
      'The request could not be completed.'
    );
  }

  return error instanceof Error ? error.message : 'Something went wrong. Please try again.';
}

/** Creates a fresh idempotency key for booking and payment mutations. */
export function createIdempotencyKey(): string {
  const uuid = globalThis.crypto?.randomUUID?.();
  return uuid ?? `${Date.now()}-${Math.random().toString(36).slice(2)}`;
}

/** Builds a query string, omitting blank, null, and undefined values. */
export function buildQuery(
  params: Record<string, string | number | boolean | null | undefined>
): string {
  const search = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') {
      search.set(key, String(value));
    }
  });
  const value = search.toString();
  return value ? `?${value}` : '';
}
