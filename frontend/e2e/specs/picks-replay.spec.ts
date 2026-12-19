// Acceptance Test
// Traces to: L2-032, L2-033, L2-034, L2-037, L2-062
// Description: Replay the saved Today picks across states, including an unlisted end time and a missing price.
import { expect, test } from '../fixtures/pages';
import { openToday } from '../fixtures/today';
import { day } from '../fixtures/day';

for (const layout of ['phone', 'desktop']) {
  const phone = layout === 'phone';
  test('See today’s picks on ' + layout, async ({ today, page }) => {
    if (!process.env['PWDEBUG']) test.setTimeout(45000);
    await page.setViewportSize(phone ? { width: 360, height: 780 } : { width: 1280, height: 900 });
    await page.emulateMedia({ colorScheme: phone ? 'light' : 'dark' });
    const second = today.alternative;
    const lead = today.pick('Animal tales storytime');
    const heading = today.main.locator('h1');
    for (const state of ['default', 'one', 'edge', 'loading', 'error'] as const) {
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
          ])
            await expect(lead.getByText(detail)).toBeVisible();
          // The reason, the check and the listing wait behind ⋯ (L2-237).
          const menu = await today.openMenu('Animal tales storytime');
          for (const detail of [
            "Why it fits: Ada loves animals, a 6-minute drive away. It starts after Ada's Ballet.",
            'Verified today',
          ])
            await expect(menu.getByText(detail)).toBeVisible();
          await expect(today.listing('Animal tales storytime')).toBeVisible();
          await page.keyboard.press('Escape');
        }
        if (state === 'default') {
          await expect(second.locator('og-pick-art svg')).toBeVisible();
          await expect(
            second.getByRole('heading', { name: 'Dinosaur dig and Lego build' }),
          ).toBeVisible();
          for (const detail of ['2:00 PM – 3:30 PM', '14 min drive', 'Free'])
            await expect(second.getByText(detail)).toBeVisible();
          const menu = await today.openMenu('Dinosaur dig and Lego build');
          for (const detail of ['Leo loves dinosaurs', 'Verified today'])
            await expect(menu.getByText(detail)).toBeVisible();
          await expect(today.listing('Dinosaur dig and Lego build')).toBeVisible();
          await page.keyboard.press('Escape');
          // Stacked on a phone, side by side on a desktop (L2-236).
          const firstCard = (await lead.boundingBox())!,
            otherCard = (await second.boundingBox())!;
          expect(otherCard.width).toBe(firstCard.width);
          if (phone) expect(otherCard.y - firstCard.y - firstCard.height).toBeCloseTo(12, 1);
          else {
            expect(otherCard.y).toBe(firstCard.y);
            expect(otherCard.x - firstCard.x - firstCard.width).toBeCloseTo(12, 1);
          }
          expect(otherCard.x + otherCard.width).toBeLessThanOrEqual(page.viewportSize()!.width);
          for (const card of [lead, second]) {
            await expect(card.getByRole('button', { name: /Add to today’s plans:/ })).toBeVisible();
          }
          await expect(
            page.getByRole('link', { name: 'Open Government Licence – City of Ottawa' }),
          ).toHaveCount(1);
        } else await expect(second).toHaveCount(0);
        if (state === 'edge') {
          await expect(heading).toHaveText('One good thing today, Maya.');
          await expect(page.getByText('10:30 AM · end unlisted')).toBeVisible();
          await expect(page.getByText('Check price')).toBeVisible();
          // A long title stays on one line, cut with an ellipsis, and is whole in its name (L2-033).
          const title = page.getByRole('heading', { name: /Saturday drop-in/ });
          expect(
            await title.evaluate(
              (t: HTMLElement) => t.offsetHeight < 1.5 * parseFloat(getComputedStyle(t).lineHeight),
            ),
          ).toBeTruthy();
        }
        if (state === 'loading') {
          const region = today.loading;
          await expect(region).toHaveAttribute('aria-busy', 'true');
          await expect(region.locator('og-skeleton[shape="art"]:visible')).toHaveCount(
            phone ? 1 : 2,
          );
        }
        if (state === 'error') {
          await expect(today.alert).toContainText('We couldn’t check today’s plans.');
          const navigations: string[] = [];
          page.on('framenavigated', (f) => navigations.push(f.url()));
          await page.route('**/api/today', (r) => r.fulfill({ json: day }));
          await today.tryAgain.click();
          await expect(page.getByRole('heading', { name: 'Splash morning' })).toBeVisible();
          await expect(today.alert).toHaveCount(0);
          expect(navigations).toEqual([]);
        }
      });
    }
  });
}
