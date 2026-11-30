import { QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';

const listProviders = vi.hoisted(() => vi.fn());
vi.mock('../lib/api/api', () => ({
  catalogApi: {
    listClinics: vi.fn().mockResolvedValue({ items: [], totalCount: 0 }),
    listSpecialties: vi.fn().mockResolvedValue([]),
    listProviders
  }
}));

import { ProviderSearchPage } from '../features/providers/ProviderSearchPage';
import { createQueryClient } from '../lib/queryClient';

function renderPage() {
  return render(
    <QueryClientProvider client={createQueryClient()}>
      <MemoryRouter future={{ v7_startTransition: true, v7_relativeSplatPath: true }}>
        <ProviderSearchPage />
      </MemoryRouter>
    </QueryClientProvider>
  );
}

describe('ProviderSearchPage', () => {
  beforeEach(() => {
    listProviders.mockReset();
    listProviders.mockResolvedValue({
      items: [
        {
          id: 'provider-1',
          clinicId: 'clinic-1',
          userId: 'user-1',
          displayName: 'Dr Ada Lovelace',
          bio: null,
          isActive: true,
          acceptsNewPatients: true,
          specialties: [{ id: 'specialty-1', name: 'Cardiology' }],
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
        }
      ],
      totalCount: 1,
      page: 1,
      pageSize: 12,
      totalPages: 1,
      hasNextPage: false,
      hasPreviousPage: false
    });
  });

  it('lists providers and applies search filters', async () => {
    renderPage();

    expect(await screen.findByText('Dr Ada Lovelace')).toBeInTheDocument();
    expect(screen.getByText('Cardiology')).toBeInTheDocument();

    await userEvent.type(screen.getByLabelText('Name'), 'Ada');
    await userEvent.click(screen.getByRole('button', { name: 'Search' }));

    await waitFor(() => {
      expect(listProviders).toHaveBeenCalledWith(
        expect.objectContaining({ search: 'Ada', page: 1 })
      );
    });
  });
});
