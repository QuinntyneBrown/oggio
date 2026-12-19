// Acceptance Test
// Traces to: L2-033, L2-034, L2-041, L2-042, L2-048
// Description: Read each reason in context and keep the full plan title on Ahead.
import { expect, test } from '../fixtures/app';
import { day } from '../fixtures/day';

test.use({ complete: true });

for (const width of [320, 1280]) {
  test(`reads the reasons on Today and Ahead at ${width}px`, async ({ today, ahead, page }) => {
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
    const daily = { ...day, picks: [first, second] };
    const long = {
      ...first,
      afterPlan: 'Ballet and contemporary dance rehearsal with the orchestra',
      reason:
        "Leo loves swimming, a 9-minute drive away. It starts after Alexandra-Marguerite's Ballet and contemporary dance rehearsal with the…",
    };
    const days = [daily, { ...day, picks: [long] }, { ...day, picks: [second, first] }];
    await page.route('**/api/today', (route) => route.fulfill({ json: daily }));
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

    await today.open();
    for (const pick of daily.picks) {
      // The strip's tooltip is the reason, and its ⋯ menu leads with it (L2-237).
      const card = today.pick(pick.title);
      await expect(card).toHaveAttribute('title', pick.reason);
      const menu = await today.openMenu(pick.title);
      await expect(menu.locator('.why')).toHaveText('Why it fits: ' + pick.reason);
      const spoken = await menu.ariaSnapshot();
      expect(spoken).toContain('Why it fits: ' + pick.reason);
      expect(spoken.indexOf(pick.reason)).toBeLessThan(spoken.indexOf('Verified today'));
      await expect(today.listing(pick.title)).toBeVisible();
      await page.keyboard.press('Escape');
    }
    await today.nav.tab('Ahead').click();
    await expect(ahead.days.first()).toContainText('After Ballet');
    await expect(ahead.days.nth(1)).toContainText('After ' + long.afterPlan);
    await expect(ahead.days.nth(2)).not.toContainText('After');
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
    await ahead.month.click();
    const detail = ahead.detail;
    await expect(detail).toContainText('After Ballet');
    await ahead.date('Monday 13 July: Verified').press('Enter');
    await expect(detail).not.toContainText('After');
    await ahead.date('Sunday 12 July: Verified').press('Enter');
    await expect(detail).toContainText('After ' + long.afterPlan);
    await expect(page.getByText('Why it fits: ' + long.reason)).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
    expect(await ahead.accessibilityIssues()).toEqual([]);
  });
}
