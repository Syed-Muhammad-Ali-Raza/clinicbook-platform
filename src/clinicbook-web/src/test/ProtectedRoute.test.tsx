import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';

const useAuthMock = vi.hoisted(() => vi.fn());
vi.mock('../lib/api/useAuth', () => ({ useAuth: useAuthMock }));

import { ProtectedRoute } from '../components/ProtectedRoute';

function renderRoute(roles?: string[]) {
  return render(
    <MemoryRouter
      initialEntries={['/private']}
      future={{ v7_startTransition: true, v7_relativeSplatPath: true }}
    >
      <Routes>
        <Route
          path="/private"
          element={
            <ProtectedRoute roles={roles}>
              <div>Protected content</div>
            </ProtectedRoute>
          }
        />
        <Route path="/login" element={<div>Sign in page</div>} />
        <Route path="/forbidden" element={<div>Forbidden page</div>} />
      </Routes>
    </MemoryRouter>
  );
}

describe('ProtectedRoute', () => {
  beforeEach(() => {
    useAuthMock.mockReset();
  });

  it('shows a loading state while auth is resolving', () => {
    useAuthMock.mockReturnValue({ status: 'loading', hasRole: vi.fn() });
    renderRoute();
    expect(screen.getByText('Checking your session…')).toBeInTheDocument();
  });

  it('redirects unauthenticated users to login', () => {
    useAuthMock.mockReturnValue({ status: 'unauthenticated', hasRole: vi.fn() });
    renderRoute();
    expect(screen.getByText('Sign in page')).toBeInTheDocument();
  });

  it('renders children for authorized users', () => {
    useAuthMock.mockReturnValue({ status: 'authenticated', hasRole: () => true });
    renderRoute(['Admin']);
    expect(screen.getByText('Protected content')).toBeInTheDocument();
  });

  it('redirects users without the required role', () => {
    useAuthMock.mockReturnValue({ status: 'authenticated', hasRole: () => false });
    renderRoute(['Admin']);
    expect(screen.getByText('Forbidden page')).toBeInTheDocument();
  });
});
