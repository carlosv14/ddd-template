import { defineConfig, devices } from "@playwright/test";

// The suite drives the app as it is deployed: the production build served by the API on a throwaway database
// (e2e/start-api.mjs). The port sits outside the range the template assigns to launch profiles.
const appUrl = "http://127.0.0.1:4175";

export default defineConfig({
  testDir: "./e2e",
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  workers: process.env.CI ? 1 : undefined,
  reporter: [["list"], ["html", { open: "never" }]],
  use: {
    baseURL: appUrl,
    trace: "on-first-retry",
  },
//#if (IsPwa)
  // The app ships as an iOS Home Screen PWA, so every test runs in WebKit with iPhone viewports:
  // a current flagship and the smallest screen still supported.
  projects: [
    {
      name: "iphone-17",
      use: { ...devices["iPhone 17"] },
    },
    {
      name: "iphone-se",
      use: { ...devices["iPhone SE (3rd gen)"] },
    },
  ],
//#else
  projects: [
    {
      name: "chromium",
      use: { ...devices["Desktop Chrome"] },
    },
  ],
//#endif
  webServer: {
    command: "node e2e/start-api.mjs",
    // The app shell answers only once the build is served and the database is migrated.
    url: `${appUrl}/`,
    env: { E2E_APP_URL: appUrl },
    reuseExistingServer: false,
    // Stop the API gracefully so start-api.mjs removes the build and the throwaway database.
    gracefulShutdown: { signal: "SIGTERM", timeout: 10_000 },
    timeout: 240_000,
  },
});
