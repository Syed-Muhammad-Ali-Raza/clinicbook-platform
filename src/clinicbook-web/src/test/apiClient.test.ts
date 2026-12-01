import { beforeEach, describe, expect, it, vi } from 'vitest';

import {
  ensureCsrfToken,
  getErrorMessage,
  createIdempotencyKey,
  buildQuery,
  resetCsrfToken
} from '../lib/api/apiClient';

describe('apiClient helpers', () => {
  beforeEach(() => {
    resetCsrfToken();
    vi.unstubAllGlobals();
  });

  it('reads the CSRF token from the API response for cross-origin clients', async () => {
    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      json: async () => ({ csrfToken: 'fresh-token' })
    });
    vi.stubGlobal('fetch', fetchMock);

    await expect(ensureCsrfToken()).resolves.toBe('fresh-token');
    expect(fetchMock).toHaveBeenCalledWith('/api/v1/auth/csrf', expect.any(Object));
  });

  it('reuses the cached CSRF token without another network request', async () => {
    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      json: async () => ({ csrfToken: 'cached-token' })
    });
    vi.stubGlobal('fetch', fetchMock);

    await expect(ensureCsrfToken()).resolves.toBe('cached-token');
    await expect(ensureCsrfToken()).resolves.toBe('cached-token');
    expect(fetchMock).toHaveBeenCalledTimes(1);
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
