import { defineConfig } from '@playwright/test';

// Opt in explicitly. Chrome registers a real endpoint for a disposable local profile.
export default defineConfig({
  testDir: './chrome-push',
  timeout: 120000,
  expect: { timeout: 15000 },
  webServer: {
    command: 'dotnet run --file e2e/live/FamilyBrowser.cs -c Release',
    cwd: process.cwd(),
    url: 'http://127.0.0.1:4786/health',
    gracefulShutdown: { signal: 'SIGTERM', timeout: 5000 },
    env: {
      OGGIO_BROWSER_PUSH: '1',
      Logging__LogLevel__Default: 'Error',
      APPLICATIONINSIGHTS_CONNECTION_STRING: '',
    },
    timeout: 180000,
  },
});
