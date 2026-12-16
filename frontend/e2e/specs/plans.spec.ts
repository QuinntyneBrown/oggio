// Acceptance Test
// Traces to: L2-025, L2-027, L2-029, L2-038, L2-049
// Description: Add a plan and follow the update to Today and Ahead.
import { expect, test } from '../fixtures/app';
test.use({ complete: true });
test('adds a Saturday lesson', async ({ today, plans, page }) => {
  await today.open();
  await today.nav.tab('Plans').click();
  await plans.addPlan({ name: 'Swimming', where: 'Ottawa' });
  await expect(plans.text('Swimming')).toBeVisible();
  await expect(plans.text('Ottawa')).toBeVisible();
  await expect(plans.main.getByRole('listitem').getByText('Ada', { exact: true })).toBeVisible();
  await expect(plans.editor.activity).not.toBeVisible();
  await expect(plans.text('Plan added. Picks now work around Swimming.')).toBeVisible();
  expect(await plans.accessibilityIssues()).toEqual([]);
  await plans.nav.tab('Today').click();
  await expect(today.text('Picks updated around your plans.')).toBeVisible();
  await today.seeWeek.click();
  await expect(page).toHaveURL('/ahead');
});

test('keeps the plan update available during pointer and keyboard interaction', async ({
  page,
  plans,
  today,
}) => {
  await page.clock.install();
  await plans.open();
  await plans.addPlan({ name: 'Dance' });
  await expect(plans.text('Dance')).toBeVisible();
  await plans.nav.tab('Today').click();
  const notice = today.status.filter({ hasText: 'Picks updated' });
  const week = today.seeWeek;
  await week.hover();
  await page.clock.runFor(32);
  await page.clock.fastForward(5000);
  await expect(notice).toBeVisible();
  await week.focus();
  await page.mouse.move(0, 0);
  await page.clock.runFor(32);
  await page.clock.fastForward(5000);
  await expect(week).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(today.dismiss).toBeFocused();
  await page.keyboard.press('Tab');
  await page.clock.runFor(32);
  await page.clock.fastForward(4500);
  await expect(notice).not.toBeVisible({ timeout: 1000 });
});
