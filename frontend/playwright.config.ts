import { availableParallelism, totalmem } from 'node:os';
import { defineConfig } from '@playwright/test';

// Two thirds of the logical processors, with 2 GB of memory for each browser.
const local = Math.max(
  2,
  Math.min(Math.floor((availableParallelism() * 2) / 3), Math.floor(totalmem() / 2 ** 31)),
);

export default defineConfig({
  testDir: 'e2e/specs',
  // Allow for a busy machine. Each assertion still has five seconds.
  timeout: 30000,
  fullyParallel: true,
  workers: process.env['CI'] ? 4 : local,
  use: {
    browserName: 'chromium',
    baseURL: 'http://127.0.0.1:4782',
    viewport: { width: 390, height: 844 },
  },
  webServer: { command: 'node e2e/serve.mjs', port: 4782 },
});
