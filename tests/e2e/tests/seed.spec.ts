import { expect, test } from '@playwright/test';

/**
 * Seed test used by Playwright Test Agents (planner, generator, healer) to bootstrap
 * the application and discover fixtures, baseURL, and initial state.
 */
//#if (IsBlazorHost)
test('seed', async ({ page }) => {
  const response = await page.goto('/');
  expect(response?.ok()).toBeTruthy();
  await expect(page.locator('body')).toBeVisible();
});
//#endif
//#if (IsApiHost)
test('seed', async ({ request }) => {
  const response = await request.get('/health/ready');
  expect(response.ok()).toBeTruthy();
  await expect(response.text()).resolves.toBe('Healthy');
});
//#endif
