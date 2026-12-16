import { defineConfig } from '@playwright/test';
import { resolve } from 'node:path';
import { randomUUID } from 'node:crypto';

// Exercise the built Angular client and the real HTTP-only cookie against a fresh local SQLite store.
const baseURL = 'http://localhost:4784';
export default defineConfig({
  testDir: './live',
  testIgnore: 'admin.spec.ts',
  timeout: 60000,
  workers: 1,
  use: {
    baseURL,
    actionTimeout: 6000,
    timezoneId: 'America/Toronto',
    viewport: { width: 390, height: 844 },
  },
  webServer: [
    // Build the test host before the standalone API locks its Release assemblies on Windows.
    {
      command: 'dotnet run --file e2e/live/FamilyBrowser.cs -c Release',
      cwd: process.cwd(),
      url: 'http://127.0.0.1:4786/health',
      gracefulShutdown: { signal: 'SIGTERM', timeout: 5000 },
      env: { Logging__LogLevel__Default: 'Error', APPLICATIONINSIGHTS_CONNECTION_STRING: '' },
      timeout: 180000,
    },
    {
      cwd: resolve('..'),
      command:
        'dotnet run -c Release --no-build --no-launch-profile --project backend/src/Oggio.Api',
      url: baseURL + '/health',
      env: {
        ASPNETCORE_URLS: baseURL,
        ASPNETCORE_ENVIRONMENT: 'Development',
        ASPNETCORE_WEBROOT: resolve('dist/oggio/browser'),
        APPLICATIONINSIGHTS_CONNECTION_STRING: '',
        ConnectionStrings__Sql: '',
        LocalDatabase: resolve('dist', 'journeys-' + randomUUID() + '.db'),
      },
    },
  ],
});
