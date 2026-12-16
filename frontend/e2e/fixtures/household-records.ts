import type { Page } from '@playwright/test';

/** Hold the first write, fail it and allow the family to retry without changing the choice. */
export async function choiceResponses(page: Page) {
  const writes: unknown[] = [];
  let release!: () => void;
  const pending = new Promise<void>((resolve) => (release = resolve));
  await page.route('**/api/household/records', async (route) => {
    const request = route.request();
    writes.push([request.method(), request.postDataJSON()]);
    if (writes.length === 1) {
      await pending;
      return route.fulfill({ status: 503 });
    }
    return route.fulfill({ status: 204 });
  });
  return { writes, release };
}

export async function storedChoices(page: Page) {
  return page.evaluate(() =>
    JSON.stringify([localStorage, sessionStorage]).match(
      /story|2026-06-05|sitterBookings|listingId/g,
    ),
  );
}

export async function recordProof(page: Page, name: string) {
  if (process.env['RECORD_REVIEW']) {
    await page.screenshot({
      path: '../.cache/record-' + name + '.png',
      fullPage: true,
      animations: 'disabled',
    });
  }
}
