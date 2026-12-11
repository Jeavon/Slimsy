import { defineConfig, devices } from '@playwright/test';

// Which demo site to test: Slimsy.TestSite (Umbraco 17, net10) or Slimsy.TestSite19 (Umbraco 19, net11)
const site = process.env.SLIMSY_TEST_SITE ?? 'Slimsy.TestSite';
const port = site === 'Slimsy.TestSite19' ? 57497 : 57496;
const baseURL = `http://localhost:${port}`;

export default defineConfig({
  testDir: './tests',
  timeout: 60_000,
  expect: { timeout: 10_000 },
  fullyParallel: true,
  workers: process.env.CI ? 2 : 4,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  reporter: process.env.CI
    ? [['github'], ['html', { open: 'never' }], ['list'], ['json', { outputFile: 'results.json' }]]
    : [['list']],
  use: {
    baseURL,
    trace: 'retain-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: {
    command: `dotnet run --no-launch-profile --urls ${baseURL}`,
    cwd: `../src/${site}`,
    url: `${baseURL}/people/`,
    reuseExistingServer: true,
    timeout: 180_000,
    stdout: 'ignore',
    stderr: 'pipe',
  },
});
