import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: './live',
  testMatch: 'admin.spec.ts',
  workers: 1,
  use: { baseURL: 'http://localhost:4782', actionTimeout: 6000 },
  webServer: [
    { command: 'node e2e/serve.mjs --admin-local', cwd: process.cwd(), port: 4783 },
    {
      command: 'dotnet run --file e2e/live/AdminBrowser.cs -c Release',
      cwd: process.cwd(),
      url: 'http://127.0.0.1:4785/health',
      gracefulShutdown: { signal: 'SIGTERM', timeout: 5000 },
      env: { Logging__LogLevel__Default: 'Error' },
      timeout: 180000,
    },
  ],
});
