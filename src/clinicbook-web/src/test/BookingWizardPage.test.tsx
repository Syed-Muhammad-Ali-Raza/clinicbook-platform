import { QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';

const holdMock = vi.hoisted(() => vi.fn());
const checkoutMock = vi.hoisted(() => vi.fn());
vi.mock('../lib/api/api', () => ({
  catalogApi: {
    getProvider: vi.fn().mockResolvedValue({
      id: 'provider-1',
      clinicId: 'clinic-1',
      userId: 'user-1',
      displayName: 'Dr Ada Lovelace',
      bio: null,
      isActive: true,
      acceptsNewPatients: true,
      specialties: [],
      services: [
        {
          id: 'service-1',
          name: 'Consultation',
          durationMinutes: 30,
          priceMinor: 5000,
          currencyCode: 'USD',
          isActive: true
        }
      ]
    }),
    getSlots: vi.fn().mockResolvedValue({
      providerId: 'provider-1',
      date: '2026-12-01',
      serviceId: 'service-1',
      timeZoneId: 'UTC',
      slots: [
        {
          startUtc: '2026-12-01T09:00:00Z',
          endUtc: '2026-12-01T09:30:00Z',
          displayStart: '09:00',
          displayEnd: '09:30',
          clinicLocalStart: '09:00',
          clinicLocalEnd: '09:30'
        }
      ]
    })
  },
  appointmentsApi: { hold: holdMock },
  paymentsApi: { checkout: checkoutMock }
}));

import { BookingWizardPage } from '../features/booking/BookingWizardPage';
import { createQueryClient } from '../lib/queryClient';

function renderPage() {
  return render(
    <QueryClientProvider client={createQueryClient()}>
      <MemoryRouter
        initialEntries={['/booking/provider-1?serviceId=service-1&startUtc=2026-12-01T09:00:00Z']}
        future={{ v7_startTransition: true, v7_relativeSplatPath: true }}
      >
        <Routes>
          <Route path="/booking/:providerId" element={<BookingWizardPage />} />
        </Routes>
      </MemoryRouter>
    </QueryClientProvider>
  );
}

describe('BookingWizardPage', () => {
  beforeEach(() => {
    holdMock.mockReset();
    checkoutMock.mockReset();
    holdMock.mockResolvedValue({ id: 'appointment-1', status: 'Held' });
    checkoutMock.mockResolvedValue({
      paymentId: 'payment-1',
      checkoutUrl: 'http://localhost/booking/success',
      status: 'Pending'
    });
  });

  it('holds the selected slot and starts checkout', async () => {
    renderPage();

    expect(await screen.findByRole('radio', { name: /09:00/ })).toBeChecked();
    await userEvent.click(screen.getByRole('button', { name: 'Continue to payment' }));

    await waitFor(() => {
      expect(holdMock).toHaveBeenCalledWith({
        providerId: 'provider-1',
        serviceId: 'service-1',
        startUtc: '2026-12-01T09:00:00Z'
      });
    });
    await waitFor(() => expect(checkoutMock).toHaveBeenCalledWith('appointment-1'));
    expect(await screen.findByText('Redirecting to secure payment…')).toBeInTheDocument();
  });
});
