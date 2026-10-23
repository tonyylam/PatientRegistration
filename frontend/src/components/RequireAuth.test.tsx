import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import { AuthContext, type AuthContextValue } from '../context/AuthContext';
import { RequireAuth } from './RequireAuth';

function renderGuard(token: string | null) {
  const value: AuthContextValue = {
    token,
    isAuthenticated: token !== null,
    login: vi.fn(),
    logout: vi.fn(),
  };

  render(
    <MemoryRouter initialEntries={['/patients']}>
      <AuthContext.Provider value={value}>
        <Routes>
          <Route path="/login" element={<p>login page</p>} />
          <Route
            path="/patients"
            element={
              <RequireAuth>
                <p>protected content</p>
              </RequireAuth>
            }
          />
        </Routes>
      </AuthContext.Provider>
    </MemoryRouter>,
  );
}

describe('RequireAuth', () => {
  it('renders the protected content when a token is present', () => {
    renderGuard('a-token');

    expect(screen.getByText('protected content')).toBeInTheDocument();
  });

  it('redirects to the login page when no token is present', () => {
    renderGuard(null);

    expect(screen.getByText('login page')).toBeInTheDocument();
    expect(screen.queryByText('protected content')).not.toBeInTheDocument();
  });
});
