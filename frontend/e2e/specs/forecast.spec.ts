// Acceptance Test
// Traces to: L2-041, L2-042, L2-043, L2-053, L2-086
// Description: Read a local week, switch ranges and inspect confidence.
import { hold } from '../fixtures/announcements';
import { expect, test } from '../fixtures/app';
import { day } from '../fixtures/day';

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

test('shows the top pick and plan on seven consecutive local dates', async ({
  today,
  ahead,
  page,
}) => {
  await page.route('**/api/forecast?days=7', (r) => r.fulfill({ json: week }));
  await today.open();
  await today.nav.tab('Ahead').click();
  await expect(page.getByRole('heading', { name: 'Coming up' })).toBeVisible();
  const seven = ahead.week;
  await expect(seven).toHaveAttribute('aria-selected', 'true');
  await seven.focus();
  await page.keyboard.press('Tab');
  await expect(ahead.howSure).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(page.getByRole('tabpanel')).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(ahead.button('Not interested: Animal tales storytime, Library')).toBeFocused();
  const list = ahead.list;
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
  // Today names its other pick. Any other day says why its pick fits.
  const reason = day.picks[0].reason;
  await expect(list.locator('.day__note')).toHaveText([
    'Plus Splash morning at 11:00 AM',
    reason,
    'Nothing fits yet',
    reason,
    reason,
    'Nothing fits yet',
    reason,
  ]);
  await expect(list.getByRole('button', { name: /^Not interested: / })).toHaveCount(5);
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
      const last = (await ahead.days.last().boundingBox())!;
      return last.y + last.height;
    })
    .toBeLessThan((await ahead.nav.tab('Ahead').boundingBox())!.y);
  for (const [index, filled] of [
    [0, 3],
    [1, 2],
    [6, 1],
  ]) {
    const bars = ahead.days.nth(index).locator('i');
    await expect(bars).toHaveCount(3);
    const colours = await bars.evaluateAll((nodes) =>
      nodes.map((node) => getComputedStyle(node).backgroundColor),
    );
    expect(colours.filter((c) => c === colours[0])).toHaveLength(filled);
    expect(colours[0]).not.toBe('rgba(0, 0, 0, 0)');
  }
  expect(await ahead.accessibilityIssues()).toEqual([]);
  await seven.press('ArrowRight');
  await expect(ahead.month).toHaveAttribute('aria-selected', 'true');
  await expect(ahead.picker.locator('button')).toHaveCount(30);
  await expect(ahead.detail.locator('og-confidence-meter')).toHaveText('Verified');
  await seven.click();
  await expect(ahead.days).toHaveCount(7);
});

test('holds the place of all seven days while they load', async ({ ahead, page }) => {
  await page.route('**/api/forecast?days=7', (r) => r.fulfill({ json: week }));
  const loaded = await hold(page, '**/api/forecast?days=7');
  await ahead.open();
  await expect(ahead.text('Checking the forecast…')).toBeVisible();
  const blanks = ahead.list.locator('.day');
  await expect(blanks).toHaveCount(7);
  // They are drawn, not read.
  await expect(ahead.days).toHaveCount(0);
  const first = (await blanks.first().boundingBox())!;
  loaded();
  await expect(ahead.days).toHaveCount(7);
  const today = (await ahead.days.first().boundingBox())!;
  expect([today.x, today.y, today.width]).toEqual([first.x, first.y, first.width]);
});

test('keeps all seven dates under the quiet week introduction', async ({ ahead, page }) => {
  const quiet = week.map((d) => ({ ...d, picks: [], confidence: 'No picks' }));
  await page.route('**/api/forecast?days=*', (r) => r.fulfill({ json: quiet }));
  await ahead.open();
  await expect(ahead.heading('Nothing nearby fits yet')).toBeVisible();
  await expect(page.getByText(/suits your family in the next 7 days/)).toBeVisible();
  await expect(ahead.link('Find events')).toHaveAttribute('href', '/explore');
  await expect(ahead.link('Review your household')).toHaveAttribute('href', '/household');
  // There is nothing to browse, so the way onward is Find events.
  await expect(ahead.button('Find outings')).toHaveCount(0);
  expect(await ahead.accessibilityIssues()).toEqual([]);
  await expect(ahead.days).toHaveCount(7);
  await expect(page.getByText('A day at home')).toHaveCount(7);
  await expect(page.getByText('Nothing fits yet')).toHaveCount(7);
  await expect(page.locator('og-day-list og-confidence-meter, .tag')).toHaveCount(0);
  await ahead.month.click();
  await expect(page.getByText(/suits your family in the next 30 days/)).toBeVisible();
  await expect(ahead.link('Find events')).toBeVisible();
});

for (const width of [320, 1280]) {
  test(
    'reads thirty local dates without refetching on selection at ' + width,
    async ({ ahead, page }) => {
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
      await ahead.open();
      await ahead.month.click();
      const grid = ahead.calendar('13 June to 12 July');
      const buttons = grid.getByRole('button');
      const detail = ahead.detail;
      await expect(
        page.getByText(
          'An early look. Most of these will change as organisers publish and confirm.',
        ),
      ).toBeVisible();
      // A phone has room for a letter.
      await expect(grid.locator('.cal__dow')).toHaveText(
        width < 768 ? [...'MTWTFSS'] : ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'],
        { useInnerText: true },
      );
      await expect(buttons).toHaveText(dates.map((d) => String(+d.date.slice(-2))));
      await expect(grid.locator('.cal__cell').first()).toHaveCSS('grid-column-start', '6');
      // From XL a date also shows its pick.
      const titles = grid.locator('.cal__pick').filter({ visible: true });
      await expect(titles).toHaveText(
        width < 1200 ? [] : dates.flatMap((d) => d.picks.slice(0, 1).map((pick) => pick.title)),
      );
      await expect(buttons.first()).toHaveAttribute('aria-pressed', 'true');
      const formatter = new Intl.DateTimeFormat('en-GB', {
        weekday: 'long',
        day: 'numeric',
        month: 'long',
        timeZone: 'UTC',
      });
      expect(
        await buttons.evaluateAll((cells) => cells.map((c) => c.getAttribute('aria-label'))),
      ).toEqual(
        dates.map(({ date, confidence, picks }) =>
          [
            formatter.format(new Date(date)) + ': ' + confidence,
            ...picks.slice(0, 1).map((pick) => pick.title),
          ].join(', '),
        ),
      );
      const legend = ahead.picker.locator('.legend span');
      await expect(legend).toHaveText(['Verified', 'Likely', 'Early look']);
      // Each level has its own number of dots, and a day with no picks has none.
      const marks = await ahead.marks();
      expect(new Set(marks.key.map((mark) => mark.width)).size).toBe(3);
      expect(marks.dates).toEqual(
        dates.map(
          (d) =>
            marks.key.find((mark) => mark.means === d.confidence) ?? {
              means: d.confidence,
              width: 0,
            },
        ),
      );
      const size = (await buttons.first().boundingBox())!;
      expect(Math.min(size.width, size.height)).toBeGreaterThanOrEqual(44);
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      await expect(detail).toContainText('Animal tales storytime');
      await expect(detail.locator('.confidence')).toHaveText('Verified');
      // The day's other pick sits in the same card.
      await expect(detail.getByRole('article')).toHaveCount(2);
      await expect(detail.getByRole('heading', { name: 'Splash morning' })).toBeVisible();
      const listing = detail.getByRole('link', { name: /See the listing/ }).first();
      await expect(listing).toHaveAttribute('href', day.picks[0].url);
      await expect(listing.locator('svg')).toHaveCSS('width', '16px');
      await expect(listing.locator('svg')).toHaveCSS('fill', 'none');
      await buttons.nth(1).click();
      await expect(detail.locator('.confidence')).toHaveText('Likely');
      await buttons.nth(2).press('Enter');
      await expect(detail.getByRole('heading', { level: 2 })).toHaveText('Monday 15 June');
      await expect(detail).toContainText("Nothing yet — we'll keep looking.");
      await expect(detail.locator('.confidence')).toHaveCount(0);
      await expect(page.getByRole('article')).toHaveCount(0);
      await buttons.last().press('Space');
      await expect(ahead.heading('Sunday 12 July')).toBeVisible();
      await expect(detail).toContainText('Family movie night');
      await expect(detail.locator('.confidence')).toHaveText('Early look');
      await expect(grid.getByRole('button', { pressed: true })).toHaveCount(1);
      await expect(buttons.last()).toHaveAttribute('aria-pressed', 'true');
      await page.locator('og-tabs').evaluate(async (tabs) => {
        await Promise.all(tabs.getAnimations({ subtree: true }).map((a) => a.finished));
      });
      expect(await ahead.accessibilityIssues()).toEqual([]);
      if (width < 992) {
        await ahead.howSure.click();
        await expect(page.getByRole('dialog')).toBeVisible();
        await page.keyboard.press('Escape');
        await expect(ahead.howSure).toBeFocused();
        await expect(buttons.last()).toHaveAttribute('aria-pressed', 'true');
      }
      expect(requests).toBe(1);
      await ahead.week.click();
      await expect(ahead.days).toHaveCount(7);
      await ahead.month.click();
      await expect(buttons.first()).toHaveAttribute('aria-pressed', 'true');
    },
  );
}

const levels = [
  "VerifiedThe organiser's listing was checked again today and it fits everyone's plans.",
  'LikelyListed recently and a good fit, but not yet checked again for that day.',
  'Early lookAn early look from listings further out. Expect it to change.',
];

for (const width of [320, 768]) {
  test('explains confidence and restores focus at ' + width, async ({ ahead, page }) => {
    await page.setViewportSize({ width, height: 800 });
    await page.emulateMedia({ colorScheme: width === 768 ? 'dark' : 'light' });
    await ahead.open();
    const help = ahead.howSure;
    await help.click();
    const dialog = ahead.help;
    await expect(dialog).toBeVisible();
    await expect(
      dialog.getByText(
        "Picks firm up as the day gets closer. Today's are always checked that morning.",
        { exact: true },
      ),
    ).toBeVisible();
    await expect(dialog.locator('li')).toHaveText(levels);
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
    await ahead.periods.evaluate(async (group) => {
      await Promise.all(
        group.getAnimations({ subtree: true }).map((animation) => animation.finished),
      );
    });
    expect(await ahead.accessibilityIssues()).toEqual([]);
    await page.keyboard.press('Escape');
    await expect(help).toBeFocused();
    await help.click();
    await ahead.gotIt.click();
    await expect(help).toBeFocused();
  });
}

test('explains confidence beside the days from LG, in both views, without a button', async ({
  ahead,
  page,
}) => {
  await page.setViewportSize({ width: 1024, height: 800 });
  await ahead.open();
  for (const range of [ahead.week, ahead.month]) {
    await range.click();
    await expect(ahead.sure.getByText(/^Picks firm up as the day gets closer\./)).toBeVisible();
    await expect(ahead.sure.getByRole('listitem')).toHaveText(levels);
    await expect(ahead.howSure).toBeHidden();
    expect(await ahead.accessibilityIssues()).toEqual([]);
  }
  // Below LG the button comes back, and a phone has no room for the panel.
  await page.setViewportSize({ width: 991, height: 800 });
  await expect(ahead.howSure).toBeVisible();
  await expect(ahead.sure).toBeVisible();
  await page.setViewportSize({ width: 767, height: 800 });
  await expect(ahead.howSure).toBeVisible();
  await expect(ahead.sure).toBeHidden();
});
