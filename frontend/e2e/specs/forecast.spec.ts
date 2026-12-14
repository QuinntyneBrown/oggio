// Acceptance Test
// Traces to: L2-041, L2-043, L2-086
// Description: Read a local week, switch ranges and inspect confidence.
import { test } from '../fixtures/app';
import { day } from '../fixtures/day';
import { expect } from '@playwright/test';

test.use({ complete: true, timezoneId: 'America/Vancouver' });

const week = [
  'Animal tales storytime',
  'Sunday songs',
  '',
  'Lego builders',
  'Pyjama storytime',
  '',
  'Family movie night',
].map((title, i) => {
  const confidence = i === 0 ? 'Verified' : i === 6 ? 'Early look' : title ? 'Likely' : 'No picks';
  const afterPlan = ['Ballet', 'Mass', null, 'Swimming'][i];
  return {
    ...day,
    date: '2026-06-' + (13 + i),
    confidence,
    picks: title
      ? [{ ...day.picks[0], title, venue: 'Library', confidence, afterPlan }, day.picks[0]]
      : [],
  };
});

test('shows the top pick and plan on seven consecutive local dates', async ({ home, page }) => {
  await page.route('**/api/forecast?days=7', (r) => r.fulfill({ json: week }));
  await home.open();
  await home.link('Ahead').click();
  await expect(page.getByRole('heading', { name: 'Coming up' })).toBeVisible();
  const seven = page.getByRole('tab', { name: 'Next 7 days' });
  await expect(seven).toHaveAttribute('aria-selected', 'true');
  await seven.focus();
  await page.keyboard.press('Tab');
  await expect(home.button('How sure?')).toBeFocused();
  const list = page.locator('og-day-list');
  await expect(list.locator('.day__name')).toHaveText([
    'Today',
    'Tomorrow',
    'Monday',
    'Tuesday',
    'Wednesday',
    'Thursday',
    'Friday',
  ]);
  await expect(list.locator('.day__date')).toHaveText([
    'Sat 13',
    'Sun 14',
    'Mon 15',
    'Tue 16',
    'Wed 17',
    'Thu 18',
    'Fri 19',
  ]);
  await expect(list.locator('.day__pick')).toHaveText(
    week.map((d) => (d.picks.length ? d.picks[0].title + ', Library' : 'A day at home')),
  );
  await expect(list.locator('.tag')).toHaveText(['After Ballet', 'After Mass', 'After Swimming']);
  await expect(list.locator('.day__note')).toHaveText(['Nothing fits yet', 'Nothing fits yet']);
  await expect(list.locator('button,a,details,[tabindex]')).toHaveCount(0);
  await expect(list.locator('.confidence')).toHaveText([
    'Verified',
    'Likely',
    'Likely',
    'Likely',
    'Early look',
  ]);
  await page.evaluate(() => window.scrollTo(0, document.documentElement.scrollHeight));
  await expect
    .poll(async () => {
      const last = (await home.days.last().boundingBox())!;
      return last.y + last.height;
    })
    .toBeLessThan((await home.link('Ahead').boundingBox())!.y);
  for (const [index, filled] of [
    [0, 3],
    [1, 2],
    [6, 1],
  ]) {
    const bars = home.days.nth(index).locator('i');
    await expect(bars).toHaveCount(3);
    const colours = await bars.evaluateAll((nodes) =>
      nodes.map((node) => getComputedStyle(node).backgroundColor),
    );
    expect(colours.filter((c) => c === colours[0])).toHaveLength(filled);
    expect(colours[0]).not.toBe('rgba(0, 0, 0, 0)');
  }
  expect(await home.accessibilityIssues()).toEqual([]);
  await seven.press('ArrowRight');
  await expect(page.getByRole('tab', { name: 'Next 30 days' })).toHaveAttribute(
    'aria-selected',
    'true',
  );
  await expect(home.days).toHaveCount(30);
  await expect(page.locator('summary og-confidence-meter')).toHaveCount(30);
  expect(await home.accessibilityIssues()).toEqual([]);
  await seven.click();
  await expect(home.days).toHaveCount(7);
});

test('keeps all seven dates under the quiet week introduction', async ({ home, page }) => {
  await page.route('**/api/forecast?days=7', (r) =>
    r.fulfill({ json: week.map((d) => ({ ...d, picks: [], confidence: 'No picks' })) }),
  );
  await page.goto('/ahead');
  await expect(page.getByText(/approved public calendars/)).toBeVisible();
  await expect(home.days).toHaveCount(7);
  await expect(page.getByText('A day at home')).toHaveCount(7);
  await expect(page.getByText('Nothing fits yet')).toHaveCount(7);
  await expect(page.locator('og-day-list og-confidence-meter, .tag')).toHaveCount(0);
});

for (const width of [320, 768, 1280]) {
  test('explains confidence and restores focus at ' + width, async ({ home, page }) => {
    await page.setViewportSize({ width, height: 800 });
    await page.goto('/ahead');
    const help = home.button('How sure?');
    await help.click();
    const dialog = page.getByRole('dialog', { name: 'How sure are we?' });
    await expect(dialog).toBeVisible();
    await expect(
      dialog.getByText(
        "Picks firm up as the day gets closer. Today's are always checked that morning.",
        { exact: true },
      ),
    ).toBeVisible();
    await expect(dialog.locator('li')).toHaveText([
      "VerifiedThe organiser's listing was checked again today and it fits everyone's plans.",
      'LikelyListed recently and a good fit, but not yet checked again for that day.',
      'Early lookAn early look from listings further out. Expect it to change.',
    ]);
    const panel = dialog.locator('.dialog__panel');
    await expect(panel).toHaveCSS('animation-name', width < 768 ? /slide-up/ : /scale-in/);
    await panel.evaluate(async (el) => {
      await Promise.all(el.getAnimations().map((a) => a.finished));
    });
    const box = (await panel.boundingBox())!;
    expect(
      Math.abs(box.y + (width < 768 ? box.height : box.height / 2) - (width < 768 ? 800 : 400)),
    ).toBeLessThan(1);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
    // The response can arrive while the period buttons are still swapping colors.
    await page.getByRole('tablist', { name: 'Forecast period' }).evaluate(async (group) => {
      await Promise.all(
        group.getAnimations({ subtree: true }).map((animation) => animation.finished),
      );
    });
    expect(await home.accessibilityIssues()).toEqual([]);
    await page.keyboard.press('Escape');
    await expect(help).toBeFocused();
    await help.click();
    await home.go('Got it');
    await expect(help).toBeFocused();
  });
}
