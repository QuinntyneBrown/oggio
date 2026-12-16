import { defineConfig } from '@playwright/test';
import config from '../playwright.config';

process.env['REAL_ZOOM'] = '1';

/** Needs a screen at least 1280 px wide. Opens windows while it runs, so it is not part of CI. */
export default defineConfig({
  ...config,
  testDir: './specs',
  testMatch: '*reflow.spec.ts',
  grep: /200% zoom/,
  workers: 2,
  webServer: { command: 'node e2e/serve.mjs', cwd: process.cwd(), port: 4782 },
});
