import { test as base } from './pages';

// Household zero receives writes 20 through 39 after the twenty warm-ups.
export const test = base.extend<{ measured: { name: string; activity: string; where: string } }>({
  measured: async ({ context, baseURL }, use) => {
    await context.addCookies([
      {
        name: '__Host-oggio',
        value: process.env['OGGIO_LATENCY_COOKIE'] ?? '',
        url: baseURL!.replace('http:', 'https:'),
        secure: true,
        httpOnly: true,
      },
    ]);
    await use({ name: 'Adanba', activity: 'Swim nba', where: 'Pool nba' });
  },
});

export { expect } from './pages';
