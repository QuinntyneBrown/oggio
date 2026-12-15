import { defineConfig } from '@playwright/test';
export default defineConfig({
  testDir: 'e2e/specs',
  // Allow for a busy machine. Each assertion still has five seconds.
  timeout: 30000,
  fullyParallel: true,
  workers: process.env['CI'] ? 4 : 6,
  use: {
    browserName: 'chromium',
    baseURL: 'http://127.0.0.1:4782',
    viewport: { width: 390, height: 844 },
  },
  webServer: { command: 'node e2e/serve.mjs', port: 4782 },
});
