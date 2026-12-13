// Acceptance Test
// Traces to: L2-032, L2-033, L2-034, L2-037
import { expect, test } from '@playwright/test';
import { openToday } from '../fixtures/today';
import { day } from '../fixtures/day';

for (const layout of ['phone', 'desktop']) {
  const phone = layout === 'phone';
  test('See today’s picks on ' + layout, async ({ page }) => {
    if (!process.env['PWDEBUG']) test.setTimeout(45000);
    await page.setViewportSize(phone ? { width: 360, height: 780 } : { width: 1280, height: 900 });
    await page.emulateMedia({ colorScheme: phone ? 'light' : 'dark' });
    const second = page.getByRole('region', { name: 'Also good today' });
    const lead = page.getByRole('article', { name: 'Animal tales storytime' });
    const heading = page.locator('main h1');
    for (const state of ['default', 'one', 'edge', 'sample', 'loading', 'error'] as const) {
      await test.step(state, async () => {
        await openToday(page, state);
        await page.evaluate(async () => {
          await document.fonts.ready;
        });
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(
          page.viewportSize()!.width,
        );
        if (state === 'default' || state === 'one') {
          await expect(heading).toHaveText(
            state === 'one' ? 'One good thing today, Maya.' : 'Two good things today, Maya.',
          );
          await expect(lead.locator('og-pick-art svg')).toBeVisible();
          for (const detail of [
            'Rockcliffe Park branch, Ottawa Public Library',
            '11:00 AM – 11:45 AM',
            '6 min drive',
            'Free',
            'Why it fits: Ada loves animals, a 6-minute drive away. It starts after Ada’s Ballet.',
            'Verified today',
          ])
            await expect(lead.getByText(detail)).toBeVisible();
          await expect(
            lead.getByRole('link', { name: /See the listing for Animal/ }),
          ).toBeVisible();
        }
        if (state === 'default') {
          await expect(second.locator('og-pick-art svg')).toBeVisible();
          await expect(
            second.getByRole('heading', { name: 'Dinosaur dig and Lego build' }),
          ).toBeVisible();
          for (const detail of [
            '2:00 PM – 3:30 PM · 14 min drive · Free',
            'Leo loves dinosaurs',
            'Verified today',
          ])
            await expect(second.getByText(detail)).toBeVisible();
          await expect(
            second.getByRole('link', { name: /See the listing for Dinosaur/ }),
          ).toBeVisible();
          const firstCard = (await lead.boundingBox())!,
            otherCard = (await second.boundingBox())!;
          expect(
            phone
              ? otherCard.y >= firstCard.y + firstCard.height
              : otherCard.x >= firstCard.x + firstCard.width,
          ).toBeTruthy();
        } else await expect(second).toHaveCount(0);
        if (state === 'edge') {
          await expect(heading).toHaveText('One good thing today, Maya.');
          await expect(page.getByText('10:30 AM · end unlisted')).toBeVisible();
          await expect(page.getByText('Check price')).toBeVisible();
          const title = page.getByRole('heading', { name: /Saturday drop-in/ });
          expect(
            await title.evaluate(
              (t: HTMLElement) =>
                t.scrollWidth <= t.clientWidth &&
                t.offsetHeight > parseFloat(getComputedStyle(t).lineHeight),
            ),
          ).toBeTruthy();
        }
        if (state === 'sample') {
          await expect(page.getByText('Family splash')).toBeVisible();
          await expect(page.getByText('Sample only')).toBeVisible();
          await expect(page.getByText(/Verified today|See the listing/)).toHaveCount(0);
        }
        if (state === 'loading') {
          const region = page.getByRole('region', { name: 'Finding today’s picks' });
          await expect(region).toHaveAttribute('aria-busy', 'true');
          await expect(region.locator('og-skeleton[shape="art"]')).toBeVisible();
        }
        if (state === 'error') {
          await expect(page.getByRole('alert')).toContainText('We couldn’t check today’s plans.');
          const navigations: string[] = [];
          page.on('framenavigated', (f) => navigations.push(f.url()));
          await page.route('**/api/today', (r) => r.fulfill({ json: day }));
          await page.route('**/api/forecast?days=7', (r) => r.fulfill({ status: 503 }));
          const forecast = phone ? undefined : page.waitForResponse('**/api/forecast?days=7');
          await page.getByRole('button', { name: 'Try again' }).click();
          if (forecast) expect((await forecast).status()).toBe(503);
          await expect(page.getByRole('heading', { name: 'Splash morning' })).toBeVisible();
          await expect(page.getByRole('alert')).toHaveCount(0);
          expect(navigations).toEqual([]);
        }
      });
    }
  });
}
