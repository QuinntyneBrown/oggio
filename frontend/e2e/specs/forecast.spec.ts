// Acceptance Test
// Traces to: L2-041, L2-042, L2-043, L2-053, L2-086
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
  await expect(page.locator('og-date-picker button')).toHaveCount(30);
  await expect(page.locator('og-day-panel og-confidence-meter')).toHaveText('Verified');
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

for (const width of [320, 1280]) {
  test(
    'reads thirty local dates without refetching on selection at ' + width,
    async ({ home, page }) => {
      await page.setViewportSize({ width, height: 850 });
      await page.emulateMedia({ colorScheme: width === 320 ? 'light' : 'dark' });
      const dates = Array.from({ length: 30 }, (_, i) => ({
        ...(week[i] ?? week[6]),
        date: new Date(Date.UTC(2026, 5, 13 + i)).toISOString().slice(0, 10),
      }));
      let requests = 0;
      await page.route('**/api/forecast?days=30', (route) => {
        requests++;
        return route.fulfill({ json: dates });
      });
      await page.goto('/ahead');
      await page.getByRole('tab', { name: 'Next 30 days' }).click();
      const grid = page.getByRole('group', { name: '13 June to 12 July' });
      const buttons = grid.getByRole('button');
      const detail = page.locator('og-day-panel');
      await expect(
        page.getByText(
          'An early look. Most of these will change as organisers publish and confirm.',
        ),
      ).toBeVisible();
      await expect(grid.locator('.cal__dow')).toHaveText([...'MTWTFSS']);
      await expect(buttons).toHaveText(dates.map((d) => String(+d.date.slice(-2))));
      await expect(buttons.first()).toHaveCSS('grid-column-start', '6');
      await expect(buttons.first()).toHaveAttribute('aria-pressed', 'true');
      const formatter = new Intl.DateTimeFormat('en-GB', {
        weekday: 'long',
        day: 'numeric',
        month: 'long',
        timeZone: 'UTC',
      });
      expect(
        await buttons.evaluateAll((cells) => cells.map((c) => c.getAttribute('aria-label'))),
      ).toEqual(dates.map((d) => formatter.format(new Date(d.date)) + ': ' + d.confidence));
      const legend = page.locator('og-date-picker .legend span');
      await expect(legend).toHaveText(['Verified', 'Likely', 'Early look']);
      const colours = await legend
        .locator('i')
        .evaluateAll((dots) => dots.map((dot) => getComputedStyle(dot).backgroundColor));
      expect(new Set(colours).size).toBe(3);
      expect(
        await grid
          .locator('.cal__dot')
          .evaluateAll((dots) => dots.map((dot) => getComputedStyle(dot).backgroundColor)),
      ).toEqual(
        dates.map(
          (d) =>
            colours[['Verified', 'Likely', 'Early look'].indexOf(d.confidence)] ??
            'rgba(0, 0, 0, 0)',
        ),
      );
      const size = (await buttons.first().boundingBox())!;
      expect(Math.min(size.width, size.height)).toBeGreaterThanOrEqual(44);
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      await expect(detail).toContainText('Animal tales storytime');
      await expect(detail.locator('.confidence')).toHaveText('Verified');
      await expect(detail.getByRole('link', { name: /See the listing/ })).toHaveAttribute(
        'href',
        day.picks[0].url,
      );
      await expect(detail.locator('a.pill svg')).toHaveCSS('width', '16px');
      await expect(detail.locator('a.pill svg')).toHaveCSS('fill', 'none');
      await buttons.nth(1).click();
      await expect(detail.locator('.confidence')).toHaveText('Likely');
      await buttons.nth(2).press('Enter');
      await expect(detail.getByRole('heading', { level: 2 })).toHaveText('Monday 15 June');
      await expect(detail).toContainText("Nothing yet — we'll keep looking.");
      await expect(detail.locator('.confidence')).toHaveCount(0);
      await expect(page.getByRole('article')).toHaveCount(0);
      await buttons.last().press('Space');
      await expect(home.heading('Sunday 12 July')).toBeVisible();
      await expect(detail).toContainText('Family movie night');
      await expect(detail.locator('.confidence')).toHaveText('Early look');
      await expect(grid.getByRole('button', { pressed: true })).toHaveCount(1);
      await expect(buttons.last()).toHaveAttribute('aria-pressed', 'true');
      await page.locator('og-tabs').evaluate(async (tabs) => {
        await Promise.all(tabs.getAnimations({ subtree: true }).map((a) => a.finished));
      });
      expect(await home.accessibilityIssues()).toEqual([]);
      await home.go('How sure?');
      await expect(page.getByRole('dialog')).toBeVisible();
      await page.keyboard.press('Escape');
      await expect(home.button('How sure?')).toBeFocused();
      await expect(buttons.last()).toHaveAttribute('aria-pressed', 'true');
      expect(requests).toBe(1);
      await page.getByRole('tab', { name: 'Next 7 days' }).click();
      await expect(home.days).toHaveCount(7);
      await page.getByRole('tab', { name: 'Next 30 days' }).click();
      await expect(buttons.first()).toHaveAttribute('aria-pressed', 'true');
    },
  );
}

for (const width of [320, 768, 1280]) {
  test('explains confidence and restores focus at ' + width, async ({ home, page }) => {
    await page.setViewportSize({ width, height: 800 });
    await page.emulateMedia({ colorScheme: width === 1280 ? 'dark' : 'light' });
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
