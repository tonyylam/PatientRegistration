import { apiRequest } from './client';

export async function requestToken(username: string, password: string): Promise<string> {
  const response = await apiRequest<{ token: string }>('/api/auth/login', {
    method: 'POST',
    body: { username, password },
    // Opt out of the global 401 interceptor — see RequestOptions.authenticated.
    authenticated: false,
  });

  return response.token;
}
