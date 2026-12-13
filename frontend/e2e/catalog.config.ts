import { defineConfig } from '@playwright/test';
export default defineConfig({
  testDir: './catalog',
  outputDir: '../dist/catalog-results',
  workers: 1,
  timeout: 90000,
});
