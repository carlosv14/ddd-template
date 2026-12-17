import { defineConfig, devices } from '@playwright/test';

const baseURL = process.env.E2E_BASE_URL ?? 'http://localhost:5200';
//#if (IsBlazorHost)
const hostProject = '../../src/DddTemplate.Web';
//#endif
//#if (IsApiHost)
const hostProject = '../../src/DddTemplate.Api';
//#endif

export default defineConfig({
  testDir: './tests',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  workers: process.env.CI ? 1 : undefined,
  reporter: 'html',
  use: {
    baseURL,
    trace: 'on-first-retry',
  },
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'] },
    },
  ],
  webServer: {
    command: `dotnet run --project ${hostProject} --no-launch-profile --urls ${baseURL}`,
    url: `${baseURL}/health/ready`,
    reuseExistingServer: !process.env.CI,
    timeout: 120_000,
    env: {
      ...process.env,
      ASPNETCORE_ENVIRONMENT: 'Development',
      //#if (IsSqlite)
      ConnectionStrings__DefaultConnection:
        process.env.ConnectionStrings__DefaultConnection ?? 'Data Source=e2e-tests.db',
      //#endif
      //#if (IsBlazorHost)
      Api__BaseAddress: baseURL,
      //#endif
    },
  },
});
