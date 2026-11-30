import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';

const loginMock = vi.hoisted(() => vi.fn());
vi.mock('../lib/api/useAuth', () => ({ useAuth: () => ({ login: loginMock }) }));

import { LoginPage } from '../features/auth/LoginPage';

describe('LoginPage', () => {
  beforeEach(() => {
    loginMock.mockReset();
  });

  it('submits credentials and shows an MFA prompt when required', async () => {
    loginMock.mockResolvedValue({ requiresMfa: true, reason: 'Enter your authenticator code.' });
    render(
      <MemoryRouter future={{ v7_startTransition: true, v7_relativeSplatPath: true }}>
        <LoginPage />
      </MemoryRouter>
    );

    await userEvent.type(screen.getByLabelText('Email'), 'patient@example.com');
    await userEvent.type(screen.getByLabelText('Password'), 'ClinicBook!2026');
    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }));

    await waitFor(() => {
      expect(loginMock).toHaveBeenCalledWith(
        'patient@example.com',
        'ClinicBook!2026',
        undefined,
        undefined
      );
    });
    expect(await screen.findByText('Enter your authenticator code.')).toBeInTheDocument();
    expect(screen.getByLabelText('Authenticator code')).toBeInTheDocument();
  });

  it('shows validation errors before submitting', async () => {
    render(
      <MemoryRouter future={{ v7_startTransition: true, v7_relativeSplatPath: true }}>
        <LoginPage />
      </MemoryRouter>
    );

    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }));
    expect(await screen.findByText('Enter a valid email address.')).toBeInTheDocument();
    expect(loginMock).not.toHaveBeenCalled();
  });
});
