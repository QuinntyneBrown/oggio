// Acceptance Test
// Traces to: L2-082, L2-085, L2-087, L2-234
// Description: Phone tabs and messages stay clear of the home bar and of the action in focus.
import type { Commitment } from '@oggio/api';
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/app';
import type { AppScreen } from '../pages/app-screen';

const height = 780;
test.use({ complete: true, viewport: { width: 360, height } });

/** Enough plans to fill more than one screen. */
async function fillPlans(page: Page) {
  const days = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];
  const plans: Commitment[] = days.flatMap((day, i) =>
    ['09:00:00', '15:00:00'].map((start, j) => ({
      id: `plan-${i}-${j}`,
      name: `Class ${i * 2 + j + 1}`,
      day,
      start,
      end: start.replace(':00:00', ':45:00'),
      who: 'Everyone',
      where: '',
    })),
  );
  await page.route('**/api/commitments', async (route) => {
    if (route.request().method() === 'GET') return route.fulfill({ json: plans });
    const added = { ...route.request().postDataJSON(), id: 'added' };
    plans.push(added);
    return route.fulfill({ json: added });
  });
}

for (const inset of [0, 34]) {
  for (const tab of ['today', 'ahead', 'plans', 'household'] as const) {
    test(`${tab} keeps its last action above the tabs with a ${inset}px safe area`, async ({
      today,
      ahead,
      plans,
      household,
      page,
    }) => {
      const screen = { today, ahead, plans, household }[tab];
      if (tab === 'plans') await fillPlans(page);
      await screen.setSafeArea(inset);
      await screen.open();
      await expect(screen.title).toBeVisible();
      await expect(page.locator('[aria-busy="true"]')).toHaveCount(0);
      if (tab === 'today') await today.waitForCarouselLayout();
      const bar = await screen.tabBar();
      expect(bar.labels).toEqual(Array(4).fill('13px'));
      expect(bar.bottom).toBe(height);
      expect(bar.linksEnd).toBeLessThanOrEqual(height - inset);
      await screen.scrollToEnd();
      await expect(screen.actions.last()).toBeInViewport({ ratio: 1 });
      // Each tab ends with 48px of space above the bar, whatever the safe area.
      expect(bar.top - (await screen.contentEnd())).toBeGreaterThanOrEqual(48);
    });
  }

  for (const width of [320, 360]) {
    test(`a saved plan message clears the tabs and focus at ${width}px with a ${inset}px safe area`, async ({
      plans,
      page,
    }) => {
      await page.setViewportSize({ width, height });
      await fillPlans(page);
      await plans.setSafeArea(inset);
      await plans.open();
      await plans.addPlan({ name: 'Swim team' });
      await expect(plans.message).toBeVisible();
      await expectClear(plans, inset);
    });
  }
}

/** The message sits 96px up, above the tabs, and no action is under it once it has focus. */
async function expectClear(screen: AppScreen, inset: number) {
  // Hold the message open: it waits while the pointer is over it.
  await screen.message.hover();
  // The message slides in, so wait for it to settle.
  const gap = async () => {
    const box = (await screen.message.boundingBox())!;
    return Math.round(height - (box.y + box.height));
  };
  await expect.poll(gap).toBe(96 + inset);
  const message = (await screen.message.boundingBox())!;
  const clearance = await screen.page.evaluate(() =>
    parseFloat(getComputedStyle(document.documentElement).scrollPaddingBottom),
  );
  expect(clearance, 'keyboard scroll clearance covers the message').toBeGreaterThanOrEqual(
    height - message.y,
  );
  const bar = await screen.tabBar();
  expect(message.y + message.height).toBeLessThanOrEqual(bar.top);

  const hidden: string[] = [];
  const count = await screen.actions.count();
  expect(count).toBeGreaterThan(0);
  await screen.nav.skipLink.focus();
  await screen.page.keyboard.press('Enter');
  for (let i = 0; i < count; i++) {
    await screen.page.keyboard.press('Tab');
    const covered = await screen.page.evaluate(() => {
      // The message's own buttons come last in the page.
      if (document.activeElement!.closest('og-toast')) return [];
      const focused = document.activeElement!.getBoundingClientRect();
      const hides = (selector: string) => {
        const box = document.querySelector(selector)!.getBoundingClientRect();
        return (
          Math.min(box.right, focused.right) - Math.max(box.left, focused.left) > 1 &&
          Math.min(box.bottom, focused.bottom) - Math.max(box.top, focused.top) > 1
        );
      };
      const name = document.activeElement!.getAttribute('aria-label');
      const label = name ?? document.activeElement!.textContent!.trim();
      return ['.toast', '.bottom-nav'].filter(hides).map((by) => `${label} is under ${by}`);
    });
    hidden.push(...covered);
  }
  expect(hidden).toEqual([]);
}
