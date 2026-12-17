// Acceptance Test
// Traces to: L2-025, L2-030, L2-233, L2-234, L2-235
// Description: Edit the same labelled weekly plan fields with a keyboard or touch at any width.
import { expectReflow } from '../fixtures/reflow';
import { hold } from '../fixtures/announcements';
import { expect, test } from '../fixtures/pages';
import { mockPlans, swimming } from '../fixtures/plans';
import { cutOptions } from '../pages/screen';
import type { PlanEditor } from '../pages/plan-editor';

const days = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];

async function expectFields(editor: PlanEditor) {
  const { activity, group, where, every, from, until } = editor;
  const fields = [activity, group, where, every, from, until];
  for (const [index, field] of fields.entries()) {
    await expect(field).toBeVisible();
    if (index) {
      const earlier = await fields[index - 1].elementHandle();
      expect(
        await field.evaluate(
          (el, prev) => !!(prev.compareDocumentPosition(el) & Node.DOCUMENT_POSITION_FOLLOWING),
          earlier,
        ),
      ).toBe(true);
    }
  }
  await expect(activity).toHaveAttribute('placeholder', 'Swimming lesson, church, soccer…');
  await expect(where).toHaveAttribute('placeholder', 'So we can allow for travel');
  const names = ['Maya', 'Luca', 'Leo', 'Everyone'];
  await expect(editor.choices).toHaveCount(names.length);
  for (const [index, name] of names.entries())
    await expect(editor.choices.nth(index)).toHaveAccessibleName(name);
  await expect(group.getByRole('radio', { checked: true })).toHaveCount(1);
  await expect(editor.days).toHaveText(days);
  expect(await cutOptions(every)).toEqual([]);
  expect(await every.evaluate((el) => el.localName)).toBe('select');
  await expect(editor.chevron).toBeVisible();
  for (const field of [from, until]) await expect(field).toHaveAttribute('type', 'time');
  const [menu, start, end] = await Promise.all(
    [every, from, until].map(async (field) => (await field.boundingBox())!),
  );
  expect([menu.y, start.y]).toEqual([end.y, end.y]);
  expect(start.x).toBeGreaterThan(menu.x + menu.width);
  expect(end.x).toBeGreaterThan(start.x + start.width);
  expect(Math.min(menu.height, start.height, end.height)).toBeGreaterThanOrEqual(48);
  expect(Math.abs(menu.width - start.width * 1.2)).toBeLessThan(1);
  expect(Math.abs(start.width - end.width)).toBeLessThan(1);
}

async function expectDefaults(editor: PlanEditor) {
  await expect(editor.activity).toHaveValue('');
  await expect(editor.where).toHaveValue('');
  await expect(editor.who('Maya')).toBeChecked();
  await expect(editor.every).toHaveValue('Saturday');
  await expect(editor.from).toHaveValue('10:00');
  await expect(editor.until).toHaveValue('11:00');
  await expect(editor.add).toBeDisabled();
}

for (const width of [320, 480, 767, 768, 1199, 1200]) {
  test(`weekly plan fields and defaults at ${width}px`, async ({ page, plans }) => {
    // Measure the resting controls. The entrance scale has its own motion checks.
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await page.setViewportSize({ width, height: 860 });
    await mockPlans(page, [swimming]);
    await plans.open();
    await plans.add.press('Enter');
    const { editor } = plans;
    await expect(editor.activity).toBeFocused();
    if (process.env['PLAN_EDITOR_REVIEW']) {
      await editor.every.selectOption('Wednesday');
      await page.screenshot({
        path: `../.cache/weekly-fields-${width}.png`,
        animations: 'disabled',
      });
      await editor.every.selectOption('Saturday');
    }
    await expectFields(editor);
    await expectDefaults(editor);
    await editor.activity.fill('   ');
    await expect(editor.add).toBeDisabled();
    await editor.activity.fill('Dance');
    await expect(editor.add).toBeEnabled();
    await page.keyboard.press('Tab');
    await expect(editor.who('Maya')).toBeFocused();
    await page.keyboard.press('ArrowRight');
    await expect(editor.who('Luca')).toBeChecked();
    await expect(editor.who('Maya')).not.toBeChecked();
    await page.keyboard.press('Tab');
    await expect(editor.where).toBeFocused();
    await page.keyboard.press('Tab');
    await expect(editor.every).toBeFocused();
    await page.keyboard.type('su');
    await expect(editor.every).toHaveValue('Sunday');
    expect(await plans.accessibilityIssues()).toEqual([]);
  });
}

async function expectDraft(editor: PlanEditor, draft: typeof swimming) {
  await expect(editor.activity).toHaveValue(draft.name);
  await expect(editor.who(draft.who)).toBeChecked();
  await expect(editor.where).toHaveValue(draft.where);
  await expect(editor.every).toHaveValue(draft.day);
  await expect(editor.from).toHaveValue(draft.start);
  await expect(editor.until).toHaveValue(draft.end);
}

const dancing = {
  ...swimming,
  id: 'dance',
  name: 'Dancing',
  day: 'Monday',
  where: 'Hall',
  start: '13:00',
  end: '14:30',
  who: 'Everyone',
};

test.describe('setup beside the list', () => {
  test.use({ viewport: { width: 1200, height: 900 }, reducedMotion: 'reduce' });

  for (const colorScheme of ['light', 'dark'] as const) {
    test(`one primary action and a labelled pane in ${colorScheme}`, async ({ page, setup }) => {
      await page.emulateMedia({ colorScheme });
      await mockPlans(page, [swimming], true);
      await setup.open('commitments');
      const editor = setup.plans;
      const pane = editor.pane('Add a plan');
      await expect(pane).toBeVisible();
      await expect(editor.saved).toBeVisible();
      await expect(editor.form).toHaveCount(1);
      await expect(editor.sheet).toHaveCount(0);
      await expect(editor.tile).toHaveCount(0);
      await expect(editor.primaryButtons).toHaveCount(1);
      await expect(editor.primaryButtons).toHaveText('Finish');
      await expect(editor.addIcon).toBeVisible();
      await expect(editor.add).toHaveClass(/btn--secondary/);
      await expectFields(editor);
      await expectDefaults(editor);
      const left = (await editor.row('Swimming').boundingBox())!;
      const right = (await pane.boundingBox())!;
      expect(left.x + left.width).toBeLessThan(right.x);
      expect(left.y).toBeGreaterThanOrEqual(right.y);
      await expect(pane).toHaveCSS('border-top-width', '1px');
      expect(await setup.accessibilityIssues()).toEqual([]);
      await editor.change('Swimming');
      await expect(editor.pane('Change Swimming')).toBeVisible();
      const row = editor.row('Swimming');
      await expect(row).toHaveAttribute('aria-current', 'true');
      await expect(row).toHaveCSS('outline-style', 'solid');
      await expectDraft(editor, swimming);
      await expect(editor.removeInPane('Swimming')).toHaveText('');
      await expect(editor.removeInPane('Swimming')).toHaveClass(/btn--danger-quiet/);
      await expect(editor.save).toHaveClass(/btn--secondary/);
      await expect(editor.cancel).toBeEnabled();
      await expect(editor.primaryButtons).toHaveText('Finish');
      await expect(editor.primaryButtons).toHaveCount(1);
      expect(await setup.accessibilityIssues()).toEqual([]);
      if (process.env['PLAN_EDITOR_REVIEW'])
        await page.screenshot({
          path: `../.cache/weekly-pane-${colorScheme}.png`,
          fullPage: true,
          animations: 'disabled',
        });
    });
  }

  test('edits by keyboard from Back to Finish in visual order', async ({ page, setup }) => {
    await mockPlans(page, [swimming, dancing], true);
    await setup.open('commitments');
    const editor = setup.plans;
    await expect(editor.saved).toBeVisible();
    await expect(setup.question('Anything you do every week?')).toBeFocused();
    await setup.previous.focus();
    await page.keyboard.press('Tab');
    await expect(setup.privacy.privacy).toBeFocused();
    for (const name of ['Dancing', 'Swimming']) {
      await page.keyboard.press('Tab');
      await expect(editor.plan(name)).toBeFocused();
    }
    await page.keyboard.press('Enter');
    await expect(editor.activity).toBeFocused();
    for (const field of [
      editor.who('Leo'),
      editor.where,
      editor.every,
      editor.from,
      editor.until,
      editor.save,
      editor.cancel,
      editor.removeInPane('Swimming'),
      setup.finish,
    ]) {
      // Native time controls can have several stops for the hour, minute and AM/PM.
      for (let i = 0; i < 5; i++) {
        await page.keyboard.press('Tab');
        if (await field.evaluate((el) => el === document.activeElement)) break;
        expect(await page.evaluate(() => (document.activeElement as HTMLInputElement).type)).toBe(
          'time',
        );
      }
      await expect(field).toBeFocused();
      await expect(field).toBeInViewport();
      if (!(await field.evaluate((el) => !!el.closest('footer')))) {
        const box = (await field.boundingBox())!;
        expect(box.y + box.height, 'tab stop above the sticky actions').toBeLessThanOrEqual(
          (await setup.footer.boundingBox())!.y,
        );
      }
    }
  });

  for (const height of [720, 844, 900]) {
    test(`the full plan editor clears the sticky footer at ${height}px high`, async ({
      page,
      setup,
    }) => {
      await page.setViewportSize({ width: 1200, height });
      await mockPlans(page, [swimming], true);
      await setup.open('commitments');
      const editor = setup.plans;
      await editor.change('Swimming');
      await expect(editor.pane('Change Swimming')).toBeVisible();
      await expectReflow(setup, 'Plan pane', {
        Activity: editor.activity,
        Who: editor.choices,
        Where: editor.where,
        Every: editor.every,
        From: editor.from,
        Until: editor.until,
        Save: editor.save,
        Cancel: editor.cancel,
        Remove: editor.removeInPane('Swimming'),
        Finish: setup.finish,
      });
    });
  }

  test('keeps a new draft and an edit from 1199 to 1200 px and back', async ({ page, setup }) => {
    const size = (width: number) => page.setViewportSize({ width, height: 900 });
    await size(1199);
    const saved = [swimming];
    await mockPlans(page, saved, true);
    await setup.open('commitments');
    const editor = setup.plans;
    await expect(editor.pane('Add a plan')).toHaveCount(0);
    await expect(editor.form).toHaveCount(0);
    await expect(editor.tile).toHaveCSS('border-top-style', 'dashed');
    await editor.tile.click();
    await expect(editor.sheet).toHaveAccessibleName('Add a regular plan');
    await editor.fill(dancing);
    await size(1200);
    await expect(editor.pane('Add a plan')).toBeVisible();
    await expect(editor.sheet).toHaveCount(0);
    await expect(editor.form).toHaveCount(1);
    await expectDraft(editor, dancing);
    await size(1199);
    await expect(editor.pane('Add a plan')).toHaveCount(0);
    await expect(editor.sheet).toHaveAccessibleName('Add a regular plan');
    await expectDraft(editor, dancing);
    await page.keyboard.press('Escape');
    await expect(editor.tile).toBeFocused();
    await editor.change('Swimming');
    await expectDraft(editor, swimming);
    await editor.where.fill('Second pool');
    await size(1200);
    await expect(editor.pane('Change Swimming')).toBeVisible();
    await expectDraft(editor, { ...swimming, where: 'Second pool' });
    await size(1199);
    await expect(editor.sheet).toHaveAccessibleName('Change plan');
    await expectDraft(editor, { ...swimming, where: 'Second pool' });
    await editor.scrim();
    await expect(editor.plan('Swimming')).toBeFocused();
    await size(1200);
    await expectDefaults(editor);
    await editor.activity.fill('Practice');
    await size(1199);
    await expect(editor.sheet).toHaveAccessibleName('Add a regular plan');
    await expect(editor.activity).toHaveValue('Practice');
    expect(saved).toEqual([swimming]);
  });

  test('locks a pane save, focuses an inline error and keeps all answers for retry', async ({
    page,
    setup,
  }) => {
    const saved = [swimming];
    await mockPlans(page, saved, true);
    await setup.open('commitments');
    const editor = setup.plans;
    const draft = { ...dancing, end: '12:30' };
    await editor.fill(draft);
    const detail = 'Enter an activity, weekday and an end time after the start.';
    await page.route(
      '**/api/commitments',
      (route) => route.fulfill({ status: 400, json: { detail } }),
      { times: 1 },
    );
    const release = await hold(page, '**/api/commitments', 'POST');
    await editor.add.click();
    const busy = setup.button('Adding plan…');
    await expect(busy).toHaveAttribute('aria-busy', 'true');
    await expect(busy).toBeDisabled();
    await expect(setup.enabledControls).toHaveCount(0);
    await expect(setup.finish).toBeDisabled();
    release();
    await expect(setup.alert).toHaveText(detail);
    await expect(setup.alert).toBeFocused();
    expect((await setup.alert.boundingBox())!.y).toBeLessThan(
      (await editor.activity.boundingBox())!.y,
    );
    for (const time of [editor.from, editor.until]) {
      await expect(time).toHaveAttribute('aria-invalid', 'true');
      await expect(time).toHaveAccessibleDescription(detail);
    }
    await expectDraft(editor, draft);
    await expect(setup.finish).toBeEnabled();
    expect(saved).toEqual([swimming]);
    expect(await setup.accessibilityIssues()).toEqual([]);
    await editor.until.fill(dancing.end);
    await expect(setup.alert).toHaveCount(0);
    await editor.add.click();
    await expect(editor.titles).toHaveText(['Dancing', 'Swimming']);
    await expect(editor.activity).toBeFocused();
    await expectDefaults(editor);
    await editor.change('Dancing');
    await editor.fill({ name: 'Gym', day: 'Saturday' });
    await editor.save.click();
    await expect(editor.titles).toHaveText(['Swimming', 'Gym']);
    await expect(editor.pane('Add a plan')).toBeVisible();
    await expect(editor.activity).toBeFocused();
    await expectDefaults(editor);
  });

  test('keeps focus on Where when selected before the next paint', async ({ page, setup }) => {
    await mockPlans(page, [dancing, swimming], true);
    await setup.open('commitments');
    const editor = setup.plans;
    const where = await editor.where.elementHandle();
    await editor.plan('Swimming').evaluate((opener, input) => {
      (opener as HTMLButtonElement).click();
      input.focus();
    }, where);
    await expect(editor.pane('Change Swimming')).toBeVisible();
    await expect(editor.where).toBeFocused();
    await page.keyboard.press('End');
    await page.keyboard.type('Second pool');
    await expect(editor.where).toHaveValue(/Second pool$/);
    await expect(editor.activity).toHaveValue('Swimming');
  });

  test('an immediate edit belongs to the selected row before the next paint', async ({
    page,
    setup,
  }) => {
    const saved = [swimming, dancing];
    await mockPlans(page, saved, true);
    await setup.open('commitments');
    const editor = setup.plans;
    await editor.changeAndTypeAtOnce('Dancing', 'Gym');
    await expect(editor.pane('Change Dancing')).toBeVisible();
    await expectDraft(editor, { ...dancing, name: 'Gym' });
    await editor.changeAndTypeAtOnce('Swimming', 'Diving');
    await expectDraft(editor, { ...swimming, name: 'Diving' });
    await editor.save.click();
    await expect(editor.titles).toHaveText(['Dancing', 'Diving']);
    expect(saved).toEqual([{ ...swimming, name: 'Diving' }, dancing]);
  });

  test('changing the selected plan resets the fields and clears a stale draft on reload', async ({
    page,
    setup,
  }) => {
    await mockPlans(page, [dancing, swimming], true);
    await setup.open('commitments');
    const editor = setup.plans;
    await editor.change('Swimming');
    await editor.where.fill('Second pool');
    await page.reload();
    await expectDraft(editor, { ...swimming, where: 'Second pool' });
    await editor.change('Dancing');
    await expectDraft(editor, dancing);
    await expect(editor.row('Swimming')).not.toHaveAttribute('aria-current');
    await page.reload();
    await expect(editor.pane('Add a plan')).toBeVisible();
    await expectDefaults(editor);
  });
});
