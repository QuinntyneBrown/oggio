import { defineConfig } from 'vitest/config';

// Small Windows runners can need more than the default five seconds while other checks run.
export default defineConfig({ test: { testTimeout: 20_000 } });
