import { describe, expect, it, vi } from 'vitest';

import {
  ensureCsrfToken,
  getErrorMessage,
  createIdempotencyKey,
  buildQuery
} from '../lib/api/apiClient';

describe('apiClient helpers', () => {
  it('returns an existing CSRF cookie without a network request', async () => {
    document.cookie = 'cb_csrf=existing-token; Path=/';
    const fetchMock = vi.fn();
    vi.stubGlobal('fetch', fetchMock);

    await expect(ensureCsrfToken()).resolves.toBe('existing-token');
    expect(fetchMock).not.toHaveBeenCalled();

    document.cookie = 'cb_csrf=; Path=/; Max-Age=0';
    vi.unstubAllGlobals();
  });

  it('requests a CSRF cookie when none exists', async () => {
    document.cookie = 'cb_csrf=; Path=/; Max-Age=0';
    const fetchMock = vi.fn().mockImplementation(() => {
      document.cookie = 'cb_csrf=fresh-token; Path=/';
      return Promise.resolve({ ok: true });
    });
    vi.stubGlobal('fetch', fetchMock);

    await expect(ensureCsrfToken()).resolves.toBe('fresh-token');
    expect(fetchMock).toHaveBeenCalledWith('/api/v1/auth/csrf', expect.any(Object));

    document.cookie = 'cb_csrf=; Path=/; Max-Age=0';
    vi.unstubAllGlobals();
  });

  it('maps API problem details to a safe message', () => {
    const error = {
      isAxiosError: true,
      message: 'Request failed with status code 409',
      response: { data: { detail: 'The selected slot is no longer available.' } }
    };

    expect(getErrorMessage(error)).toBe('The selected slot is no longer available.');
  });

  it('maps field errors before generic messages', () => {
    const error = {
      isAxiosError: true,
      message: 'Request failed',
      response: { data: { errors: { Email: ['Email is already in use.'] } } }
    };

    expect(getErrorMessage(error)).toBe('Email is already in use.');
  });

  it('creates unique idempotency keys and omits blank query values', () => {
    expect(createIdempotencyKey()).not.toBe(createIdempotencyKey());
    expect(buildQuery({ search: 'doctor', page: 2, clinicId: '', specialtyId: undefined })).toBe(
      '?search=doctor&page=2'
    );
  });
});
