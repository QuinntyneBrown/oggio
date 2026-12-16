// Acceptance Test
// Traces to: L2-025, L2-028, L2-234, L2-235
// Description: Keep Plans modal at every width, lock a save, recover a draft and restore focus.
import { expect, test } from '../fixtures/pages';
import { hold } from '../fixtures/announcements';
import { mockPlans, swimming } from '../fixtures/plans';

for (const width of [320, 575, 576, 767, 768, 1200]) {
  test(`Plans sheet and actions at ${width}px`, async ({ page, plans }) => {
    const height = 850;
    await page.setViewportSize({ width, height });
    await page.emulateMedia({ colorScheme: width % 2 ? 'dark' : 'light', reducedMotion: 'reduce' });
    const saved = [swimming];
    await mockPlans(page, saved);
    const { editor } = plans;
    await plans.open();
    await plans.add.press('Enter');
    await expect(editor.sheet).toHaveAccessibleName('Add a regular plan');
    await expect(editor.sheet).toHaveAttribute('aria-modal', 'true');
    await expect(editor.activity).toBeFocused();
    await expect(editor.add).toBeDisabled();
    await expect(editor.remove).toHaveCount(0);
    await editor.activity.fill('Abandoned');
    await page.keyboard.press('Escape');
    await expect(plans.add).toBeFocused();

    const opener = editor.plan('Swimming');
    await opener.press('Enter');
    await expect(editor.sheet).toHaveAccessibleName('Change plan');
    await expect(editor.activity).toHaveValue('Swimming');
    await expect(editor.who('Leo')).toBeChecked();
    await expect(editor.every).toHaveValue('Tuesday');
    await expect(editor.remove).toBeVisible();
    await expect(editor.trash).toBeVisible();
    if (process.env['PLAN_EDITOR_REVIEW'])
      await page.screenshot({ path: `../.cache/weekly-edit-${width}.png`, animations: 'disabled' });
    const box = (await editor.panel.boundingBox())!;
    const activity = (await editor.activity.boundingBox())!;
    const primary = (await editor.save.boundingBox())!;
    const remove = (await editor.remove.boundingBox())!;
    expect(Math.abs(box.x * 2 + box.width - width)).toBeLessThan(1);
    if (width < 768) expect(box.y + box.height).toBeCloseTo(height, 0);
    else expect(box.y * 2 + box.height).toBeCloseTo(height, 0);
    expect(primary.x + primary.width).toBeCloseTo(activity.x + activity.width, 0);
    if (width < 576) {
      expect(primary.y + primary.height).toBeLessThan(remove.y);
      expect(primary.width).toBeCloseTo(activity.width, 0);
      expect(remove.width).toBeCloseTo(activity.width, 0);
    } else {
      expect(primary.width).toBeGreaterThanOrEqual(200);
      expect(primary.y).toBeCloseTo(remove.y, 0);
      expect(remove.x).toBeCloseTo(activity.x, 0);
      expect(remove.x + remove.width).toBeLessThan(primary.x);
    }
    await editor.activity.fill('Not saved');
    await editor.scrim();
    await expect(editor.sheet).toBeHidden();
    await expect(opener).toBeFocused();
    expect(saved).toEqual([swimming]);
  });
}

for (const change of [false, true]) {
  const action = change ? 'Saving…' : 'Adding plan…';
  test(`holds the sheet for ${action} and keeps a refused draft`, async ({ page, plans }) => {
    const { editor } = plans;
    const saved = change ? [swimming] : [];
    await mockPlans(page, saved);
    await plans.open();
    const opener = change ? editor.plan('Swimming') : plans.add;
    await opener.click();
    await editor.fill({ ...swimming, name: 'Practice', day: 'Monday' });
    const url = change ? '**/api/commitments/swim' : '**/api/commitments';
    await page.route(url, (route) => route.fulfill({ status: 503 }), { times: 1 });
    const release = await hold(page, url, change ? 'PUT' : 'POST');
    const submit = change ? editor.save : editor.add;
    await submit.press('Enter');
    const busy = plans.button(action);
    await expect(busy).toHaveAttribute('aria-busy', 'true');
    await expect(busy).toBeDisabled();
    for (const field of [
      editor.activity,
      editor.who('Leo'),
      editor.where,
      editor.every,
      editor.from,
      editor.until,
    ])
      await expect(field).toBeDisabled();
    await page.keyboard.press('Escape');
    await editor.scrim();
    await expect(busy).toBeVisible();
    release();
    await expect(plans.alert).toHaveText("Couldn't update your plans. Please try again.");
    await expect(plans.alert).toBeFocused();
    expect((await plans.alert.boundingBox())!.y).toBeLessThan(
      (await editor.activity.boundingBox())!.y,
    );
    await expect(editor.activity).toHaveValue('Practice');
    await expect(editor.every).toHaveValue('Monday');
    await expect(editor.who('Leo')).toBeChecked();
    await expect(editor.where).toHaveValue('Pool');
    await submit.click();
    await expect(editor.sheet).toBeHidden();
    await expect(change ? editor.plan('Practice') : plans.add).toBeFocused();
    expect(saved).toEqual([
      { ...swimming, id: change ? 'swim' : 'new', name: 'Practice', day: 'Monday' },
    ]);
  });
}

test('replaces the editor with confirmation and returns to the same draft on Keep it', async ({
  page,
  plans,
}) => {
  await mockPlans(page, [swimming]);
  await plans.open();
  const { editor } = plans;
  await editor.change('Swimming');
  await editor.where.fill('New pool');
  await editor.remove.press('Enter');
  await expect(editor.confirmation('Swimming')).toBeVisible();
  await expect(editor.panel).toBeHidden();
  await editor.keep.press('Enter');
  await expect(editor.remove).toBeFocused();
  await expect(editor.where).toHaveValue('New pool');
  await page.keyboard.press('Escape');
  await expect(editor.plan('Swimming')).toBeFocused();
});
