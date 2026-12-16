// Acceptance Test
// Traces to: L2-025, L2-028, L2-030, L2-031, L2-038, L2-225, L2-233, L2-234
// Description: Finish with the saved weekly plans only, or choose a free week.
import { expect, test } from '../fixtures/pages';
import { hold } from '../fixtures/announcements';
import { mockPlans, swimming } from '../fixtures/plans';
import { expectReflow } from '../fixtures/reflow';

const empty = 'Nothing yet. Add one, or finish if your weeks are free.';
const lead = "Lessons, clubs, church. We'll plan around them, with time to get there and back.";

for (const width of [320, 1199, 1200, 1440]) {
  test(`free weeks can finish without creating any plans at ${width}px`, async ({
    page,
    setup,
    today,
  }) => {
    await page.setViewportSize({ width, height: width === 320 ? 640 : 900 });
    await page.emulateMedia({
      colorScheme: width === 320 || width === 1440 ? 'dark' : 'light',
      reducedMotion: 'reduce',
    });
    await mockPlans(page, [], true);
    const writes: string[] = [];
    page.on('request', (request) => {
      if (request.method() !== 'GET')
        writes.push(request.method() + ' ' + new URL(request.url()).pathname);
    });
    await setup.open('commitments');
    const editor = setup.plans;
    await expect(setup.question('Anything you do every week?')).toBeVisible();
    await expect(setup.text(lead)).toBeVisible();
    await expect(setup.text(empty)).toBeVisible();
    await expect(editor.calendar).toBeVisible();
    await expect(editor.note).toHaveCount(0);
    await expect(setup.noPlans).toBeEnabled();
    await expect(editor.primaryButtons).toHaveText('No regular plans — finish');
    if (width < 1200) {
      await expect(editor.tile).toBeVisible();
      await expect(editor.tilePlus).toBeVisible();
    } else {
      await expect(editor.add).toBeDisabled();
      await expect(editor.tile).toHaveCount(0);
    }
    expect(await setup.accessibilityIssues()).toEqual([]);
    if (process.env['PLAN_EDITOR_REVIEW'])
      await page.screenshot({
        path: `../.cache/weekly-empty-${width}.png`,
        animations: 'disabled',
      });
    const request = page.waitForRequest('**/api/steps/commitments');
    await setup.noPlans.press('Enter');
    expect((await request).postDataJSON()).toEqual({});
    await expect(page).toHaveURL(today.path);
    await expect(today.status).toContainText("You're all set, Maya. Here's today.");
    expect(writes).toEqual(['PUT /api/steps/commitments']);
  });
}

for (const width of [390, 1200]) {
  test(`cancel, change, add and remove during setup at ${width}px`, async ({
    page,
    setup,
    plans,
  }) => {
    await page.setViewportSize({ width, height: 844 });
    await page.emulateMedia({
      colorScheme: width < 1200 ? 'dark' : 'light',
      reducedMotion: 'reduce',
    });
    const saved = [swimming];
    await mockPlans(page, saved, true);
    const writes: string[] = [];
    page.on('request', (request) => {
      const path = new URL(request.url()).pathname;
      if (path.startsWith('/api/commitments') && request.method() !== 'GET')
        writes.push(request.method());
    });
    await setup.open('commitments');
    const editor = setup.plans;
    await expect(editor.note).toHaveText('1 plan saved');
    await expect(editor.note).toBeVisible();
    await expect(setup.footer).toContainText('1 plan saved');
    await expect(setup.finish).toBeEnabled();
    await editor.change('Swimming');
    await editor.activity.fill('Not saved');
    if (width < 1200) await page.keyboard.press('Escape');
    else {
      await editor.cancel.press('Enter');
      await expect(editor.pane('Add a plan')).toBeVisible();
      await expect(editor.activity).toBeFocused();
      await expect(editor.activity).toHaveValue('');
    }
    await expect(editor.plan('Swimming')).toBeVisible();
    expect(writes).toEqual([]);
    await page.reload();
    await editor.change('Swimming');
    await editor.activity.fill('Diving');
    await editor.save.press('Enter');
    await expect(editor.plan('Diving')).toBeVisible();
    await expect(editor.note).toHaveText('1 plan saved');
    if (width < 1200) await editor.tile.click();
    await editor.addPlan({ name: 'Choir' });
    await expect(editor.note).toHaveText('2 plans saved');
    await expect(editor.titles).toHaveText(['Diving', 'Choir']);
    await expectReflow(setup, 'Saved plans', {
      Diving: editor.plan('Diving'),
      Choir: editor.plan('Choir'),
      Finish: setup.finish,
    });
    if (process.env['PLAN_EDITOR_REVIEW'])
      await page.screenshot({
        path: `../.cache/weekly-saved-${width}.png`,
        animations: 'disabled',
      });
    for (const name of ['Diving', 'Choir']) {
      await editor.change(name);
      const remove = width < 1200 ? editor.remove : editor.removeInPane(name);
      await remove.press('Enter');
      await expect(editor.confirmation()).toHaveCount(0);
      await expect(editor.plan(name)).toHaveCount(0);
      await expect(plans.undo).toHaveCount(0);
      if (width === 1200) {
        await expect(editor.pane('Add a plan')).toBeVisible();
        await expect(editor.activity).toBeFocused();
        await expect(editor.activity).toHaveValue('');
      } else await expect(editor.tile).toBeFocused();
      if (name === 'Diving') await expect(editor.note).toHaveText('1 plan saved');
    }
    await expect(setup.text(empty)).toBeVisible();
    await expect(editor.note).toHaveCount(0);
    await expect(setup.noPlans).toBeEnabled();
    expect(writes).toEqual(['PUT', 'POST', 'DELETE', 'DELETE']);
    expect(saved).toEqual([]);
  });
}

test('Finish locks the whole pane and sends just the saved plans step', async ({
  page,
  setup,
  today,
}) => {
  await page.setViewportSize({ width: 1200, height: 800 });
  const saved = [swimming];
  await mockPlans(page, saved, true);
  await setup.open('commitments');
  const editor = setup.plans;
  await editor.activity.fill('Unsubmitted');
  const release = await hold(page, '**/api/steps/commitments', 'PUT');
  const request = page.waitForRequest('**/api/steps/commitments');
  await setup.finish.click();
  expect((await request).postDataJSON()).toEqual({});
  await expect(setup.button('Finishing…')).toHaveAttribute('aria-busy', 'true');
  await expect(setup.enabledControls).toHaveCount(0);
  release();
  await expect(page).toHaveURL(today.path);
  await expect(today.status).toContainText("You're all set, Maya. Here's today.");
  expect(saved).toEqual([swimming]);
  expect(await page.evaluate(() => sessionStorage.getItem('draft.plan'))).toBeNull();
});

test('a full pane explains the limit and still allows edits', async ({ page, setup }) => {
  await page.setViewportSize({ width: 1200, height: 800 });
  const saved = Array.from({ length: 30 }, (_, i) => ({
    ...swimming,
    id: String(i),
    name: 'Plan ' + i,
  }));
  await mockPlans(page, saved, true);
  await setup.open('commitments');
  const editor = setup.plans;
  await expect(editor.note).toHaveText('30 plans saved');
  await editor.activity.fill('Another');
  await expect(editor.add).toBeDisabled();
  await expect(editor.add).toHaveAccessibleDescription('You can keep up to 30 weekly plans.');
  await editor.change('Plan 29');
  await expect(editor.activity).toBeFocused();
  await expect(editor.save).toBeEnabled();
  await editor.removeInPane('Plan 29').click();
  await expect(editor.note).toHaveText('29 plans saved');
  await editor.activity.fill('Another');
  await expect(editor.add).toBeEnabled();
});
