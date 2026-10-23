import { useState } from 'react';
import type { FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';

export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();

  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [usernameError, setUsernameError] = useState<string | null>(null);
  const [passwordError, setPasswordError] = useState<string | null>(null);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    // Clear previous results first so a resubmit never shows a stale error.
    setSubmitError(null);
    const missingUsername = username.trim().length === 0;
    const missingPassword = password.trim().length === 0;
    setUsernameError(missingUsername ? 'Username is required' : null);
    setPasswordError(missingPassword ? 'Password is required' : null);

    // Required-field validation blocks the request entirely — no network call is made.
    if (missingUsername || missingPassword) {
      return;
    }

    setIsSubmitting(true);
    try {
      await login(username, password);
      navigate('/patients', { replace: true });
    } catch {
      // Always the generic message, whichever field was actually wrong.
      setSubmitError('Invalid username or password');
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <main style={{ maxWidth: '20rem', margin: '4rem auto', fontFamily: 'system-ui' }}>
      <h1>Patient Registration</h1>

      <form onSubmit={handleSubmit} noValidate>
        <div>
          <label htmlFor="username">Username</label>
          <input
            id="username"
            name="username"
            value={username}
            onChange={(event) => setUsername(event.target.value)}
            autoComplete="username"
          />
          {usernameError !== null && (
            <p data-testid="username-error" role="alert">
              {usernameError}
            </p>
          )}
        </div>

        <div>
          <label htmlFor="password">Password</label>
          <input
            id="password"
            name="password"
            type="password"
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            autoComplete="current-password"
          />
          {passwordError !== null && (
            <p data-testid="password-error" role="alert">
              {passwordError}
            </p>
          )}
        </div>

        <button type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Signing in…' : 'Sign in'}
        </button>

        {submitError !== null && (
          <p data-testid="login-error" role="alert">
            {submitError}
          </p>
        )}
      </form>
    </main>
  );
}
