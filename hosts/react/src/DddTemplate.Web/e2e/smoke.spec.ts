import { expect, test } from "@playwright/test";

test("home page renders the app shell", async ({ page }) => {
  await page.goto("/");

  await expect(page).toHaveTitle("DddTemplate");
  await expect(page.getByRole("heading", { level: 1, name: "DddTemplate" })).toBeVisible();
});

//#if (IsPwa)
test("home page carries the iOS Home Screen install metadata", async ({ page }) => {
  await page.goto("/");

  await expect(page.locator('link[rel="apple-touch-icon"]')).toHaveAttribute("href", "/apple-touch-icon.png");
  await expect(page.locator('meta[name="apple-mobile-web-app-capable"]')).toHaveAttribute("content", "yes");
});

//#endif
test("API requests reach the backend through the dev server proxy", async ({ request }) => {
  const response = await request.get("/api/does-not-exist");

  expect(response.status()).toBe(404);
  expect(response.headers()["content-type"]).toContain("application/problem+json");
  const problem = (await response.json()) as { errors: { code: string }[] };
  expect(problem.errors[0]?.code).toBe("api.not_found");
});
