import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';

import { Alert, EmptyState, LoadingState, Pagination, StatusBadge } from '../components/ui';

describe('shared UI components', () => {
  it('renders alerts with the correct accessibility role', () => {
    render(<Alert tone="error">Slot unavailable</Alert>);
    expect(screen.getByRole('alert')).toHaveTextContent('Slot unavailable');
  });

  it('renders loading and empty states', () => {
    render(
      <>
        <LoadingState label="Loading slots…" />
        <EmptyState title="No slots">Choose another date.</EmptyState>
      </>
    );
    expect(screen.getByRole('status')).toHaveTextContent('Loading slots…');
    expect(screen.getByText('No slots')).toBeInTheDocument();
  });

  it('uses a semantic badge for appointment status', () => {
    render(<StatusBadge status="PendingPayment" />);
    expect(screen.getByText('PendingPayment')).toHaveClass('badge-pendingpayment');
  });

  it('disables pagination controls at the boundaries', async () => {
    const onPageChange = vi.fn();
    render(<Pagination page={1} pageSize={20} totalCount={45} onPageChange={onPageChange} />);

    expect(screen.getByRole('button', { name: 'Previous' })).toBeDisabled();
    await userEvent.click(screen.getByRole('button', { name: 'Next' }));
    expect(onPageChange).toHaveBeenCalledWith(2);
    expect(screen.getByText('Page 1 of 3')).toBeInTheDocument();
  });
});
