import { expect, test } from '@playwright/test';

const TOKEN_STORAGE_KEY = 'patientRegistration.token';

test.describe('session handling', () => {
  // Scenario 5
  test('visiting a protected page while logged out redirects to login', async ({ page }) => {
    await page.goto('/patients');

    await expect(page).toHaveURL('/login');
    await expect(page.getByRole('button', { name: 'Sign in' })).toBeVisible();
  });

  test('visiting a protected detail page while logged out redirects to login', async ({ page }) => {
    await page.goto('/patients/00000000-0000-0000-0000-000000000001');

    await expect(page).toHaveURL('/login');
  });

  // Scenario 6 — the global 401 interceptor.
  //
  // A no-longer-valid token is seeded directly into localStorage instead of waiting out
  // the real 5-minute expiry, which would make this test take over five minutes. What is
  // under test here is the FRONTEND's reaction to a 401 on an already-authenticated page;
  // the Api's own lifetime validation is covered deterministically by the
  // "An_expired_token_returns_401" case in PatientsControllerTests.
  test('a rejected token on a protected page clears the session and redirects to login', async ({
    page,
  }) => {
    await page.addInitScript(
      ([key, value]) => {
        window.localStorage.setItem(key, value);
      },
      [TOKEN_STORAGE_KEY, 'eyJhbGciOiJIUzI1NiJ9.expired-and-unsigned.payload'],
    );

    await page.goto('/patients');

    await expect(page).toHaveURL('/login');
    const storedToken = await page.evaluate((key) => window.localStorage.getItem(key), TOKEN_STORAGE_KEY);
    expect(storedToken).toBeNull();
  });

  test('signing out clears the session and returns to login', async ({ page }) => {
    await page.goto('/login');
    await page.getByLabel('Username').fill('tonyl');
    await page.getByLabel('Password').fill('register');
    await page.getByRole('button', { name: 'Sign in' }).click();
    await expect(page).toHaveURL('/patients');

    await page.getByTestId('logout-button').click();

    await expect(page).toHaveURL('/login');
    const storedToken = await page.evaluate((key) => window.localStorage.getItem(key), TOKEN_STORAGE_KEY);
    expect(storedToken).toBeNull();
  });

  test('a registered patient survives a page refresh while signed in', async ({ page }) => {
    await page.goto('/login');
    await page.getByLabel('Username').fill('tonyl');
    await page.getByLabel('Password').fill('register');
    await page.getByRole('button', { name: 'Sign in' }).click();
    await expect(page).toHaveURL('/patients');

    await page.reload();

    // Still on /patients, not bounced to /login — the token survived in localStorage.
    await expect(page).toHaveURL('/patients');
    await expect(page.getByRole('heading', { name: 'Patients' })).toBeVisible();
  });
});
