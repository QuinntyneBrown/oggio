import { defineConfig } from '@playwright/test';

// The latency driver owns Kestrel and passes only the ephemeral local port.
const port = process.env['OGGIO_LATENCY_PORT'];
if (!port || !/^\d{4,5}$/.test(port)) throw new Error('Run through tools/latency.mjs --browser');

export default defineConfig({
  testDir: './latency',
  use: { baseURL: 'http://127.0.0.1:' + port, timezoneId: 'America/Toronto', actionTimeout: 8000 },
});
