import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it, vi } from 'vitest';
import { ApiError } from '../api/client';
import { AuthContext, type AuthContextValue } from '../context/AuthContext';
import { LoginPage } from './LoginPage';

function renderLoginPage(overrides: Partial<AuthContextValue> = {}) {
  const login = overrides.login ?? vi.fn().mockResolvedValue(undefined);
  const value: AuthContextValue = {
    token: null,
    isAuthenticated: false,
    login,
    logout: vi.fn(),
    ...overrides,
  };

  render(
    <MemoryRouter>
      <AuthContext.Provider value={value}>
        <LoginPage />
      </AuthContext.Provider>
    </MemoryRouter>,
  );

  return { login };
}

describe('LoginPage', () => {
  it('shows required-field errors and makes no login call when submitted empty', async () => {
    const { login } = renderLoginPage();

    await userEvent.click(screen.getByRole('button', { name: /sign in/i }));

    expect(screen.getByText('Username is required')).toBeInTheDocument();
    expect(screen.getByText('Password is required')).toBeInTheDocument();
    expect(login).not.toHaveBeenCalled();
  });

  it('shows only the password error when just the password is missing', async () => {
    const { login } = renderLoginPage();

    await userEvent.type(screen.getByLabelText(/username/i), 'tonyl');
    await userEvent.click(screen.getByRole('button', { name: /sign in/i }));

    expect(screen.queryByText('Username is required')).not.toBeInTheDocument();
    expect(screen.getByText('Password is required')).toBeInTheDocument();
    expect(login).not.toHaveBeenCalled();
  });

  it('calls login with the entered credentials', async () => {
    const { login } = renderLoginPage();

    await userEvent.type(screen.getByLabelText(/username/i), 'tonyl');
    await userEvent.type(screen.getByLabelText(/password/i), 'register');
    await userEvent.click(screen.getByRole('button', { name: /sign in/i }));

    expect(login).toHaveBeenCalledWith('tonyl', 'register');
  });

  it('renders the login-error element when the API rejects the credentials', async () => {
    const login = vi.fn().mockRejectedValue(new ApiError(401, 'Invalid username or password'));
    renderLoginPage({ login });

    await userEvent.type(screen.getByLabelText(/username/i), 'tonyl');
    await userEvent.type(screen.getByLabelText(/password/i), 'wrong');
    await userEvent.click(screen.getByRole('button', { name: /sign in/i }));

    expect(await screen.findByTestId('login-error')).toHaveTextContent(
      'Invalid username or password',
    );
  });

  it('clears a previous error when the form is resubmitted', async () => {
    const login = vi
      .fn()
      .mockRejectedValueOnce(new ApiError(401, 'Invalid username or password'))
      .mockResolvedValueOnce(undefined);
    renderLoginPage({ login });

    await userEvent.type(screen.getByLabelText(/username/i), 'tonyl');
    await userEvent.type(screen.getByLabelText(/password/i), 'wrong');
    await userEvent.click(screen.getByRole('button', { name: /sign in/i }));
    expect(await screen.findByTestId('login-error')).toBeInTheDocument();

    await userEvent.clear(screen.getByLabelText(/password/i));
    await userEvent.type(screen.getByLabelText(/password/i), 'register');
    await userEvent.click(screen.getByRole('button', { name: /sign in/i }));

    expect(screen.queryByTestId('login-error')).not.toBeInTheDocument();
  });
});
