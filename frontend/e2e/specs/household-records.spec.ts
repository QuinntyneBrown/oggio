// Acceptance Test
// Traces to: L2-071, L2-084, L2-247
// Description: Save one real pick or record a recent sitter date by keyboard without keeping a list.
import { expect, test } from '../fixtures/pages';
import { choiceResponses, recordProof, storedChoices } from '../fixtures/household-records';
import { mockPlans, swimming } from '../fixtures/plans';
import { openToday } from '../fixtures/today';

for (const [width, colorScheme] of [
  [320, 'light'],
  [1280, 'dark'],
] as const) {
  test.describe('Private choices at ' + width, () => {
    test.use({ colorScheme, viewport: { width, height: 860 }, reducedMotion: 'reduce' });

    test('a save is distinct from a listing visit or plan and can be retried', async ({
      page,
      today,
    }) => {
      const { writes, release } = await choiceResponses(page);
      await openToday(page, 'default');
      const title = 'Animal tales storytime';
      // Save waits in the pick's ⋯ menu, after the listing (L2-237).
      await today.openMenu(title);
      await today.listing(title).focus();
      await page.keyboard.press('ArrowDown');
      const save = today.saveEvent(title);
      await expect(save).toBeFocused();
      expect(writes).toEqual([]);
      await save.press('Enter');
      await expect(today.more(title)).toBeFocused();
      await today.openMenu(title);
      await today.saveEvent(title, 'Saving…').press('Enter');
      await expect.poll(() => writes.length).toBe(1);
      release();
      await expect(today.text('Couldn’t save this event.')).toBeVisible();
      await today.openMenu(title);
      const retry = today.saveEvent(title, 'Retry save');
      await expect(retry).toBeVisible();
      expect(await today.accessibilityIssues()).toEqual([]);
      await retry.press('Space');
      await expect(today.more(title)).toBeFocused();
      await today.openMenu(title);
      const saved = today.saveEvent(title, 'Saved');
      await expect(saved).toHaveAttribute('aria-disabled', 'true');
      await saved.press('Enter');
      await today.openMenu('Dinosaur dig and Lego build');
      await expect(today.saveEvent('Dinosaur dig and Lego build')).toBeVisible();
      expect(writes).toEqual(Array(2).fill(['POST', { listingId: 'story' }]));
      expect(await storedChoices(page)).toBeNull();
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      expect(await today.accessibilityIssues()).toEqual([]);
      await recordProof(page, 'today-' + width);
      await page.reload();
      await today.openMenu(title);
      await expect(save).toBeVisible();
      expect(writes).toHaveLength(2);
    });

    test('only eligible dates are sent and failure preserves the field for retry', async ({
      page,
      plans,
    }) => {
      await page.clock.setFixedTime(new Date('2026-06-14T02:00:00Z'));
      const { writes, release } = await choiceResponses(page);
      await mockPlans(page, [swimming]);
      await plans.open();
      await expect(plans.sitterDate).toBeVisible();
      await expect(plans.sitterDate).toHaveAttribute('max', '2026-06-13');
      await expect(plans.sitterDate).toHaveAttribute('min', '2026-04-15');
      for (const date of ['', '2026-04-14', '2026-06-14']) {
        await plans.sitterDate.fill(date);
        await plans.recordDate.press('Enter');
        await expect(plans.sitterDate).toBeFocused();
        await expect(plans.sitterDate).toHaveAttribute('aria-invalid', 'true');
        await expect(plans.alert).toContainText('Choose today or a date in the past 59 days.');
      }
      expect(writes).toEqual([]);
      await plans.sitterDate.fill('2026-06-05');
      await plans.recordDate.press('Enter');
      await expect(plans.button('Recording…')).toBeVisible();
      await expect(plans.sitterDate).toBeDisabled();
      await page.keyboard.press('Enter');
      await expect.poll(() => writes.length).toBe(1);
      release();
      await expect(plans.alert).toContainText('Couldn’t record this date.');
      await expect(plans.sitterDate).toHaveValue('2026-06-05');
      expect(await plans.accessibilityIssues()).toEqual([]);
      await plans.button('Try again').press('Enter');
      await expect(plans.status).toHaveText('Date recorded.');
      await expect(plans.sitterDate).toHaveValue('');
      expect(writes).toEqual(Array(2).fill(['POST', { date: '2026-06-05' }]));
      expect(await storedChoices(page)).toBeNull();
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      expect(await plans.accessibilityIssues()).toEqual([]);
      await recordProof(page, 'plans-' + width);
      await page.reload();
      await expect(plans.sitterDate).toHaveValue('');
      await expect(plans.text('Date recorded.')).toHaveCount(0);
    });
  });
}
