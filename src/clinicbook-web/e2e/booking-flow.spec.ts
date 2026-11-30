import { expect, test, type Page, type Route } from '@playwright/test';

const provider = {
  id: '11111111-1111-1111-1111-111111111111',
  clinicId: '22222222-2222-2222-2222-222222222222',
  userId: '33333333-3333-3333-3333-333333333333',
  displayName: 'Dr Ada Lovelace',
  bio: 'Cardiology consultations.',
  isActive: true,
  acceptsNewPatients: true,
  specialties: [{ id: '44444444-4444-4444-4444-444444444444', name: 'Cardiology' }],
  services: [
    {
      id: '55555555-5555-5555-5555-555555555555',
      name: 'Consultation',
      durationMinutes: 30,
      priceMinor: 5000,
      currencyCode: 'USD',
      isActive: true
    }
  ]
};

const slot = {
  startUtc: '2026-12-01T09:00:00Z',
  endUtc: '2026-12-01T09:30:00Z',
  displayStart: '09:00',
  displayEnd: '09:30',
  clinicLocalStart: '09:00',
  clinicLocalEnd: '09:30'
};

function paged<T>(items: T[]) {
  return {
    items,
    totalCount: items.length,
    page: 1,
    pageSize: 20,
    totalPages: 1,
    hasNextPage: false,
    hasPreviousPage: false
  };
}

async function mockApi(page: Page) {
  await page.route('**/api/v1/**', async (route: Route) => {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname;
    const method = request.method();

    if (path === '/api/v1/auth/csrf') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        headers: { 'set-cookie': 'cb_csrf=e2e-csrf-token; Path=/' },
        body: JSON.stringify({ csrfToken: 'e2e-csrf-token' })
      });
      return;
    }
    if (path === '/api/v1/auth/me') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          user: {
            id: '33333333-3333-3333-3333-333333333333',
            email: 'patient@example.com',
            firstName: 'Ada',
            lastName: 'Patient',
            emailConfirmed: true,
            roles: ['Patient'],
            clinicId: null,
            mfaEnabled: false
          }
        })
      });
      return;
    }
    if (path === '/api/v1/clinics') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(paged([]))
      });
      return;
    }
    if (path === '/api/v1/specialties') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(provider.specialties)
      });
      return;
    }
    if (path === '/api/v1/providers') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(paged([provider]))
      });
      return;
    }
    if (path === `/api/v1/providers/${provider.id}`) {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(provider)
      });
      return;
    }
    if (path === `/api/v1/providers/${provider.id}/schedule`) {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ providerId: provider.id, days: [] })
      });
      return;
    }
    if (path === `/api/v1/providers/${provider.id}/slots`) {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          providerId: provider.id,
          date: url.searchParams.get('date') ?? '2026-12-01',
          serviceId: provider.services[0]?.id,
          timeZoneId: 'UTC',
          slots: [slot]
        })
      });
      return;
    }
    if (path === '/api/v1/appointments' && method === 'GET') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(paged([]))
      });
      return;
    }
    if (path === '/api/v1/appointments/hold' && method === 'POST') {
      await route.fulfill({
        status: 201,
        contentType: 'application/json',
        body: JSON.stringify({
          id: '66666666-6666-6666-6666-666666666666',
          clinicId: provider.clinicId,
          providerId: provider.id,
          serviceId: provider.services[0]?.id,
          patientId: '77777777-7777-7777-7777-777777777777',
          startUtc: slot.startUtc,
          endUtc: slot.endUtc,
          status: 'Held',
          priceMinor: 5000,
          currencyCode: 'USD',
          confirmedAtUtc: null,
          cancellationReason: null,
          rescheduleCount: 0
        })
      });
      return;
    }
    if (path === '/api/v1/payments/checkout' && method === 'POST') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          paymentId: '88888888-8888-8888-8888-888888888888',
          checkoutUrl: '/booking/success',
          status: 'Pending'
        })
      });
      return;
    }

    await route.fulfill({
      status: 404,
      contentType: 'application/problem+json',
      body: JSON.stringify({
        status: 404,
        title: 'Not found',
        detail: `Unmocked ${method} ${path}`
      })
    });
  });
}

test.describe('booking flow', () => {
  test('searches, selects a slot, and starts payment', async ({ page }) => {
    await mockApi(page);
    await page.goto('/');

    await page.getByRole('link', { name: 'Find a provider', exact: true }).first().click();
    await expect(page.getByRole('heading', { name: 'Find care' })).toBeVisible();
    await page.getByRole('link', { name: 'View availability' }).click();

    await expect(page.getByRole('heading', { name: provider.displayName })).toBeVisible();
    await page.getByRole('link', { name: /09:00/ }).first().click();

    await expect(page.getByRole('heading', { name: 'Complete your booking' })).toBeVisible();
    await page.getByRole('button', { name: 'Continue to payment' }).click();

    await expect(page.getByRole('heading', { name: 'Payment submitted' })).toBeVisible();
  });
});
