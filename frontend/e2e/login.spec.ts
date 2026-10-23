import { expect, test } from '@playwright/test';

const VALID_USERNAME = 'tonyl';
const VALID_PASSWORD = 'register';

test.describe('login', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/login');
  });

  // Scenario 1
  test('valid credentials land on the patient list', async ({ page }) => {
    await page.getByLabel('Username').fill(VALID_USERNAME);
    await page.getByLabel('Password').fill(VALID_PASSWORD);
    await page.getByRole('button', { name: 'Sign in' }).click();

    await expect(page).toHaveURL('/patients');
    await expect(page.getByRole('heading', { name: 'Patients' })).toBeVisible();
  });

  // Scenario 2
  test('a wrong username shows the generic error and stays on the login page', async ({ page }) => {
    await page.getByLabel('Username').fill('not-tonyl');
    await page.getByLabel('Password').fill(VALID_PASSWORD);
    await page.getByRole('button', { name: 'Sign in' }).click();

    await expect(page.getByTestId('login-error')).toHaveText('Invalid username or password');
    await expect(page).toHaveURL('/login');
  });

  // Scenario 3
  test('a wrong password shows the generic error and stays on the login page', async ({ page }) => {
    await page.getByLabel('Username').fill(VALID_USERNAME);
    await page.getByLabel('Password').fill('not-register');
    await page.getByRole('button', { name: 'Sign in' }).click();

    await expect(page.getByTestId('login-error')).toHaveText('Invalid username or password');
    await expect(page).toHaveURL('/login');
  });

  // Scenario 4
  test('an empty form shows inline validation and sends no login request', async ({ page }) => {
    let loginRequests = 0;
    await page.route('**/api/auth/login', async (route) => {
      loginRequests += 1;
      await route.continue();
    });

    await page.getByRole('button', { name: 'Sign in' }).click();

    await expect(page.getByTestId('username-error')).toHaveText('Username is required');
    await expect(page.getByTestId('password-error')).toHaveText('Password is required');
    await expect(page.getByTestId('login-error')).toHaveCount(0);
    expect(loginRequests).toBe(0);
  });

  test('a missing password alone shows only the password error and sends no request', async ({
    page,
  }) => {
    let loginRequests = 0;
    await page.route('**/api/auth/login', async (route) => {
      loginRequests += 1;
      await route.continue();
    });

    await page.getByLabel('Username').fill(VALID_USERNAME);
    await page.getByRole('button', { name: 'Sign in' }).click();

    await expect(page.getByTestId('password-error')).toHaveText('Password is required');
    await expect(page.getByTestId('username-error')).toHaveCount(0);
    expect(loginRequests).toBe(0);
  });
});
