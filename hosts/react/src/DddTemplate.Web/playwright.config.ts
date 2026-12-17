import { defineConfig, devices } from "@playwright/test";

// The suite drives the real stack: the API on a throwaway database (e2e/start-api.mjs), and the Vite dev
// server proxying /api to it. Both ports sit outside the range the template assigns to launch profiles.
const apiUrl = "http://127.0.0.1:4175";
const webUrl = "http://127.0.0.1:4174";

export default defineConfig({
  testDir: "./e2e",
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  workers: process.env.CI ? 1 : undefined,
  reporter: [["list"], ["html", { open: "never" }]],
  use: {
    baseURL: webUrl,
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
  webServer: [
    {
      command: "node e2e/start-api.mjs",
      url: `${apiUrl}/health`,
      env: { E2E_API_URL: apiUrl },
      reuseExistingServer: false,
      timeout: 180_000,
    },
    {
      command: "npx vite --host 127.0.0.1 --port 4174 --strictPort",
      url: webUrl,
      env: { VITE_API_PROXY_TARGET: apiUrl },
      reuseExistingServer: false,
      timeout: 60_000,
    },
  ],
});
