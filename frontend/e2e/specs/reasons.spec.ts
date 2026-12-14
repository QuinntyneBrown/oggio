// Acceptance Test
// Traces to: L2-033, L2-034, L2-041, L2-042, L2-048
// Description: Read each reason in context and keep the full plan title on Ahead.
import { expect } from '@playwright/test';
import { test } from '../fixtures/app';
import { day } from '../fixtures/day';

test.use({ complete: true });

for (const width of [320, 1280]) {
  test(`reads the reasons on Today and Ahead at ${width}px`, async ({ home, page }) => {
    await page.setViewportSize({ width, height: 850 });
    const first = {
      ...day.picks[0],
      minutes: 9,
      reason: "Leo loves swimming, a 9-minute drive away. It starts after Ada's Ballet.",
      afterPlan: 'Ballet',
    };
    const second = {
      ...first,
      title: 'Garden tour',
      when: '2:00 PM – 3:00 PM',
      minutes: 14,
      reason: 'A 14-minute drive that fits your schedule.',
      afterPlan: null,
    };
    const today = { ...day, picks: [first, second] };
    const long = {
      ...first,
      afterPlan: 'Ballet and contemporary dance rehearsal with the orchestra',
      reason:
        "Leo loves swimming, a 9-minute drive away. It starts after Alexandra-Marguerite's Ballet and contemporary dance rehearsal with the…",
    };
    const days = [today, { ...day, picks: [long] }, { ...day, picks: [second, first] }];
    await page.route('**/api/today', (route) => route.fulfill({ json: today }));
    await page.route('**/api/forecast?days={7,30}', (route) =>
      route.fulfill({
        json: Array.from(
          { length: Number(new URL(route.request().url()).searchParams.get('days')) },
          (_, i) => ({
            ...(days[i] ?? day),
            date: new Date(Date.UTC(2026, 6, 11 + i)).toISOString().slice(0, 10),
          }),
        ),
      }),
    );

    await home.open();
    for (const pick of today.picks) {
      const card = page.getByRole('article', { name: pick.title });
      const why = card.locator('.why');
      await expect(why).toHaveText('Why it fits: ' + pick.reason);
      await expect(why.locator('svg')).toHaveAttribute('aria-hidden', 'true');
      const spoken = await card.ariaSnapshot();
      expect(spoken).toContain('Why it fits: ' + pick.reason);
      expect(spoken.indexOf(pick.reason)).toBeLessThan(spoken.indexOf('Verified today'));
      await expect(card.getByRole('link', { name: /See the listing/ })).toBeVisible();
    }
    await home.link('Ahead').click();
    await expect(home.days.first()).toContainText('After Ballet');
    await expect(home.days.nth(1)).toContainText('After ' + long.afterPlan);
    await expect(home.days.nth(2)).not.toContainText('After');
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
    await page.getByRole('tab', { name: 'Next 30 days' }).click();
    const detail = page.locator('og-day-panel');
    await expect(detail).toContainText('After Ballet');
    await home.button('Monday 13 July: Verified').press('Enter');
    await expect(detail).not.toContainText('After');
    await home.button('Sunday 12 July: Verified').press('Enter');
    await expect(detail).toContainText('After ' + long.afterPlan);
    await expect(page.getByText('Why it fits: ' + long.reason)).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
    expect(await home.accessibilityIssues()).toEqual([]);
  });
}
