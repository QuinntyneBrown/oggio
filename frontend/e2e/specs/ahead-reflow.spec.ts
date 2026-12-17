// Acceptance Test
// Traces to: L2-041, L2-042, L2-043, L2-080, L2-085, L2-086
// Description: The week, month and How sure stay usable at 320 px and 200% zoom in each theme.
import type { Day } from '@oggio/api';
import type { Page } from '@playwright/test';
import { hold } from '../fixtures/announcements';
import { day } from '../fixtures/day';
import { household } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';
import {
  appearances,
  expectReadable,
  expectReflow,
  reflowSizes,
  setView,
} from '../fixtures/reflow';

const levels = ['Verified', 'Likely', 'Early look', 'No picks'];
const title = 'Saturday drop-in: build, paint and tell stories with the Children’s Festival team';

/** Thirty days from Saturday 13 June, with a long pick, a plan to follow and quiet days. */
const month: Day[] = Array.from({ length: 30 }, (_, i) => {
  const confidence = levels[i % 4];
  const pick = { ...day.picks[0], confidence, title: i % 8 ? 'Sunday songs' : title };
  return {
    ...day,
    date: new Date(Date.UTC(2026, 5, 13 + i)).toISOString().slice(0, 10),
    confidence,
    optionCount: confidence === 'No picks' ? 0 : 1234,
    picks: confidence === 'No picks' ? [] : [{ ...pick, afterPlan: 'Swimming lesson' }, pick],
  };
});
const quiet = month.map((item) => ({
  ...item,
  confidence: 'No picks',
  picks: [],
  optionCount: 0,
}));

async function forecast(page: Page, days: Day[]) {
  await page.route('**/api/household', (route) => route.fulfill({ json: household() }));
  await page.route('**/api/forecast**', (route) => {
    const count = Number(new URL(route.request().url()).searchParams.get('days'));
    return route.fulfill({ json: days.slice(0, count) });
  });
}

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test.describe(`${size.name} in ${appearance.name}`, () => {
      test.beforeEach(({ page }) => setView(page, size, appearance));
      const theme = appearance.name === 'Light' ? 'light' : 'dark';

      test('seven days, loading, failing and quiet', async ({ ahead, page }) => {
        const ranges = { 'Next 7 days': ahead.week, 'Next 30 days': ahead.month };
        await forecast(page, month);
        await page.route('**/api/forecast**', (route) => route.fulfill({ status: 503 }), {
          times: 1,
        });
        const loaded = await hold(page, '**/api/forecast**');
        await ahead.open();
        await expect(ahead.text('Checking the forecast…')).toBeVisible();
        expect(await ahead.colourScheme()).toBe(theme);
        await expectReflow(ahead, 'Loading', { ...ranges, 'How sure?': ahead.howSure });
        expect(await ahead.accessibilityIssues()).toEqual([]);
        loaded();
        await expect(ahead.alert).toBeVisible();
        await expectReflow(ahead, 'Failed', {
          ...ranges,
          'Try again': ahead.button('Try again'),
          'Back to Today': ahead.link('Back to Today'),
        });
        expect(await ahead.accessibilityIssues()).toEqual([]);
        await ahead.button('Try again').press('Enter');
        await expect(ahead.days).toHaveCount(7);
        await expectReflow(ahead, 'Week', {
          ...ranges,
          'How sure?': ahead.howSure,
          'Browse all': page.getByRole('button', { name: /^Browse/ }),
          'View outings': ahead.list.getByRole('button'),
        });
        await expectReadable(ahead.list.locator('og-confidence-meter'), 'Week confidence');
        await expectReadable(ahead.list.locator('.day__pick'), 'Week picks');
        expect(await ahead.accessibilityIssues()).toEqual([]);

        await forecast(page, quiet);
        await page.reload();
        await expect(ahead.list.getByText('A day at home')).toHaveCount(7);
        await expectReflow(ahead, 'Quiet week', {
          ...ranges,
          'Find events': ahead.link('Find events'),
          'Review your household': ahead.link('Review your household'),
        });
        await expectReadable(ahead.list.getByText('A day at home'), 'Quiet week');
        expect(await ahead.accessibilityIssues()).toEqual([]);
      });

      test('thirty days, a chosen date and an empty one', async ({ ahead, page }) => {
        await forecast(page, month);
        await ahead.open();
        await ahead.month.press('Enter');
        const dates = ahead.picker.getByRole('button');
        await expect(dates).toHaveCount(30);
        await expectReflow(ahead, 'Month', {
          'Next 7 days': ahead.week,
          'How sure?': ahead.howSure,
          'each date': dates,
        });
        await expectReadable(ahead.picker.locator('.legend span'), 'Calendar key');
        for (const [at, level] of levels.entries()) {
          await dates.nth(at).press('Enter');
          await expect(dates.nth(at)).toHaveAttribute('aria-pressed', 'true');
          if (level === 'No picks') {
            await expect(ahead.detail).toContainText('Nothing yet');
            await expectReflow(ahead, 'Empty date', { 'the date': dates.nth(at) });
            await expectReadable(ahead.detail.getByText(/^Nothing yet/), 'Empty date');
          } else {
            await expectReflow(ahead, level, {
              'See the listing': ahead.detail.getByRole('link'),
              'Browse this day': page.getByRole('button', { name: /on this day/ }),
            });
            await expectReadable(ahead.detail.getByText(level, { exact: true }), level);
          }
          expect(await ahead.accessibilityIssues(), level).toEqual([]);
        }
      });

      test('How sure, from the week and the month', async ({ ahead, page }) => {
        await forecast(page, month);
        await ahead.open();
        for (const range of [ahead.week, ahead.month]) {
          await range.press('Enter');
          await ahead.howSure.press('Enter');
          await expect(ahead.help).toBeVisible();
          await expectReflow(ahead, 'How sure', {
            Close: ahead.help.getByRole('button', { name: 'Close' }),
            'Got it': ahead.gotIt,
          });
          await expectReadable(ahead.help.locator('og-confidence-meter'), 'How sure levels');
          await expectReadable(ahead.help.getByRole('listitem'), 'How sure explanations');
          expect(await ahead.accessibilityIssues()).toEqual([]);
          if (size.height === 400) {
            // The text is taller than the dialog here, so the keyboard must be able to scroll it.
            const text = ahead.help.getByRole('group', { name: 'How sure are we?' });
            await text.evaluate((body) => body.scrollTo(0, 0));
            await ahead.help.getByRole('button', { name: 'Close' }).focus();
            await page.keyboard.press('Tab');
            await expect(text).toBeFocused();
            await page.keyboard.press('End');
            await expect.poll(() => text.evaluate((body) => body.scrollTop)).toBeGreaterThan(0);
            await page.keyboard.press('Tab');
            await expect(ahead.gotIt).toBeFocused();
          }
          await ahead.gotIt.press('Enter');
          await expect(ahead.howSure).toBeFocused();
        }
      });
    });
  }
}
