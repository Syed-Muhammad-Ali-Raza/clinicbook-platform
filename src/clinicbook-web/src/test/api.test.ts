import { beforeEach, describe, expect, it, vi } from 'vitest';

const getMock = vi.hoisted(() => vi.fn());
const postMock = vi.hoisted(() => vi.fn());
const putMock = vi.hoisted(() => vi.fn());
const deleteMock = vi.hoisted(() => vi.fn());

vi.mock('../lib/api/apiClient', () => ({
  API_BASE_URL: '/api/v1',
  apiClient: { get: getMock, post: postMock, put: putMock, delete: deleteMock },
  buildQuery: (params: Record<string, string | number | boolean | null | undefined>) => {
    const search = new URLSearchParams();
    Object.entries(params).forEach(([key, value]) => {
      if (value !== undefined && value !== null && value !== '') {
        search.set(key, String(value));
      }
    });
    const value = search.toString();
    return value ? `?${value}` : '';
  },
  createIdempotencyKey: () => 'test-idempotency-key',
  ensureCsrfToken: vi.fn(),
  getErrorMessage: vi.fn()
}));

import { adminApi, appointmentsApi, authApi, catalogApi, paymentsApi } from '../lib/api/api';

describe('typed API client', () => {
  beforeEach(() => {
    getMock.mockReset();
    postMock.mockReset();
    putMock.mockReset();
    deleteMock.mockReset();
  });

  it('maps auth responses and normalizes MFA reasons', async () => {
    postMock.mockResolvedValueOnce({
      data: { requiresMfa: true, mfaRequiredReason: 'MFA required' }
    });
    await expect(authApi.login({ email: 'a@b.com', password: 'secret' })).resolves.toEqual({
      requiresMfa: true,
      mfaRequiredReason: 'MFA required',
      reason: 'MFA required'
    });
    expect(postMock).toHaveBeenCalledWith('/auth/login', { email: 'a@b.com', password: 'secret' });

    getMock.mockResolvedValueOnce({ data: { user: { id: 'user-1' } } });
    await expect(authApi.getMe()).resolves.toEqual({ id: 'user-1' });
    expect(getMock).toHaveBeenCalledWith('/auth/me');
  });

  it('uses the documented provider and slot endpoints', async () => {
    getMock.mockResolvedValueOnce({ data: { items: [], totalCount: 0 } });
    await catalogApi.listProviders({ search: 'ada', page: 2 });
    expect(getMock).toHaveBeenCalledWith('/providers?search=ada&page=2&pageSize=12');

    getMock.mockResolvedValueOnce({ data: { slots: [] } });
    await catalogApi.getSlots('provider-1', '2026-12-01', 'service-1', 'Europe/London');
    expect(getMock).toHaveBeenCalledWith(
      '/providers/provider-1/slots?date=2026-12-01&serviceId=service-1&timeZone=Europe%2FLondon'
    );
  });

  it('sends idempotency keys and CSRF-protected mutations through the shared client', async () => {
    postMock.mockResolvedValueOnce({ data: { id: 'appointment-1' } });
    await appointmentsApi.hold({
      providerId: 'provider-1',
      serviceId: 'service-1',
      startUtc: '2026-12-01T09:00:00Z'
    });
    expect(postMock).toHaveBeenCalledWith('/appointments/hold', expect.any(Object), {
      headers: { 'Idempotency-Key': 'test-idempotency-key' }
    });

    postMock.mockResolvedValueOnce({ data: { checkoutUrl: 'https://checkout.example' } });
    await paymentsApi.checkout('appointment-1');
    expect(postMock).toHaveBeenCalledWith(
      '/payments/checkout',
      { appointmentId: 'appointment-1' },
      { headers: { 'Idempotency-Key': 'test-idempotency-key' } }
    );

    putMock.mockResolvedValueOnce({ data: { id: 'user-2' } });
    await adminApi.updateUser('user-2', { roles: ['Patient'], isActive: true });
    expect(putMock).toHaveBeenCalledWith('/admin/users/user-2', {
      roles: ['Patient'],
      isActive: true
    });

    deleteMock.mockResolvedValueOnce({ data: undefined });
    await adminApi.deleteClinic('clinic-1');
    expect(deleteMock).toHaveBeenCalledWith('/admin/clinics/clinic-1');
  });
});
