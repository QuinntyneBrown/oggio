// Acceptance Test
// Traces to: L2-088, L2-089, L2-225, L2-231
// Description: Audit every group at phone, tablet and desktop sizes in both colour schemes.
import { hold } from '../fixtures/announcements';
import { answerLocation } from '../fixtures/geolocation';
import { resumeSetup } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';
import { mockPlans, swimming } from '../fixtures/plans';
import { groups, restoreGroup } from '../fixtures/saved-setup';
import { checkGroup, problem } from '../fixtures/setup-checks';

for (const width of [360, 768, 1280]) {
  for (const colorScheme of ['light', 'dark'] as const) {
    test.describe(width + 'px ' + colorScheme, () => {
      test.use({ viewport: { width, height: 900 }, colorScheme, reducedMotion: 'reduce' });
      for (const key of groups) {
        test(key + ' through save, failure and correction', async ({ page, setup }) => {
          test.setTimeout(90_000);
          const check = checkGroup(setup, key);
          if (key !== 'commitments') {
            await resumeSetup(page, key, '');
            await expect(setup.current).toBeFocused();
            await check('initial', ['Back to the previous question']);
            if (key === 'partner' || key === 'children') {
              await setup.years.fill('121');
              await setup.years.press('Tab');
              await expect(setup.alert).toBeVisible();
              await check('age');
              await setup.years.fill(key === 'partner' ? '37' : '9');
              await setup.personName.fill('Leo');
              await setup.option('Books').press('Space');
              await check('corrected');
              if (key === 'children') {
                for (let index = 2; index <= 10; index++) {
                  await setup.addChild.press('Enter');
                  await expect(setup.personName).toHaveValue('');
                  if (index === 2) await check('new child');
                  await setup.personName.fill('Alexandra-' + index);
                }
                await expect(setup.addChild).toBeDisabled();
                await check('child limit', ['Continue']);
              }
            }
            if (key === 'about') {
              await setup.radio('Just me').check();
              await setup.firstName.fill('  ');
              await setup.firstName.press('Enter');
              await expect(setup.alert).toBeVisible();
              await check('name');
            }
            await page.evaluate(() => sessionStorage.clear());
          }
          await restoreGroup(setup, key);
          expect(await setup.colourScheme()).toBe(colorScheme);
          await check('saved', [
            'Back to the previous question',
            key === 'commitments' ? 'Finish' : 'Continue',
          ]);
          if (key === 'children') {
            await setup.childCards.last().press('Enter');
            await expect(setup.personName).toHaveCount(0);
            await check('closed', ['Add another child']);
          }
          if (key === 'about') {
            await setup.radio('Just me').check();
            await expect(setup.removalWarning).toBeVisible();
            await check('removal warning');
          }
          if (key === 'driving') {
            await setup.radio('None').check();
            await setup.slider().press('End');
            await check('walking');
          }
          const route = '**/api/steps/' + key;
          await page.route(route, (r) => r.abort(), { times: 1 });
          const release = await hold(page, route, 'PUT');
          try {
            await setup.primary.press('Enter');
            await expect(setup.primary).toHaveAttribute('aria-busy', 'true');
            await check('saving');
          } finally {
            release();
          }
          await expect(setup.alert.first()).toBeFocused();
          await check('offline');
          if (key !== 'commitments') {
            const errors = problem[key];
            await page.route(
              route,
              (r) =>
                r.fulfill({
                  status: 400,
                  json: { detail: 'Some answers need another look.', errors },
                }),
              { times: 1 },
            );
            await setup.continue.press('Enter');
            await expect(setup.alert.first()).toHaveText('Some answers need another look.');
            await expect(setup.alert.nth(1)).toBeVisible();
            await check('errors');
          }
        });
      }

      test('device permission, waiting and found', async ({ page, setup }) => {
        const check = checkGroup(setup, 'location');
        await answerLocation(page, 'denied');
        await resumeSetup(page, 'location');
        await setup.useMyLocation.press('Enter');
        await expect(setup.alert).toBeVisible();
        await check('denied');
        await answerLocation(page, 'found');
        await page.route('**/api/location', (r) => r.fulfill({ json: { placeName: 'Ottawa' } }));
        const release = await hold(page, '**/api/location', 'POST');
        try {
          await setup.useMyLocation.press('Enter');
          await expect(setup.button('Finding you…')).toBeVisible();
          await check('finding');
        } finally {
          release();
        }
        await expect(setup.text('Found you near Ottawa')).toBeVisible();
        await check('found');
      });

      test('load, create, edit and remove a weekly plan', async ({ page, setup }) => {
        test.setTimeout(90_000);
        const check = checkGroup(setup, 'commitments');
        const editor = setup.plans;
        await mockPlans(page, [], true);
        const url = '**/api/commitments';
        await page.route(url, (r) => r.abort(), { times: 1 });
        const release = await hold(page, url);
        try {
          await setup.open('commitments');
          await expect(setup.text('Loading your plans…')).toBeVisible();
          await check('loading');
        } finally {
          release();
        }
        await expect(setup.alert).toBeVisible();
        await check('load failure');
        await setup.button('Try again').press('Enter');
        await expect(setup.noPlans).toBeEnabled();
        await check('empty', ['No regular plans — finish']);
        if (width < 1200) await setup.addPlan.press('Enter');
        await expect(editor.activity).toBeVisible();
        await check('add');
        await editor.fill({ name: 'Choir', start: '12:00', end: '11:00' });
        const detail = 'Enter an activity, weekday and an end time after the start.';
        await page.route(url, (route) => route.fulfill({ status: 400, json: { detail } }), {
          times: 1,
        });
        await editor.add.press('Enter');
        await expect(setup.alert).toHaveText(detail);
        await expect(editor.until).toHaveAttribute('aria-invalid', 'true');
        await check('invalid times');
        await editor.fill({ end: '13:00' });
        await page.route(url, (r) => r.abort(), { times: 1 });
        const adding = await hold(page, url, 'POST');
        try {
          await editor.add.press('Enter');
          await expect(editor.activity).toBeDisabled();
          await check('adding');
        } finally {
          adding();
        }
        await expect(setup.alert).toBeVisible();
        await check('failed');
        await editor.add.press('Enter');
        await expect(editor.plan('Choir')).toBeVisible();
        await editor.change('Choir');
        await expect(editor.save).toBeEnabled();
        if (width >= 1200) await editor.plan('Choir').hover();
        await check('edit', ['Save changes']);
        await editor.where.fill('Park');
        const updating = await hold(page, url + '/*', 'PUT');
        try {
          await editor.save.press('Enter');
          await expect(editor.activity).toBeDisabled();
          await check('updating');
        } finally {
          updating();
        }
        await expect(editor.save).toHaveCount(0);
        await editor.change('Choir');
        await expect(editor.where).toHaveValue('Park');
        const removing = await hold(page, url + '/*', 'DELETE');
        try {
          await (width >= 1200 ? editor.removeInPane('Choir') : editor.remove).press('Enter');
          await expect(editor.activity).toBeDisabled();
          await check('removing');
        } finally {
          removing();
        }
        await expect(setup.noPlans).toBeEnabled();
        await check('removed');
        await mockPlans(
          page,
          Array.from({ length: 30 }, (_, i) => ({ ...swimming, id: String(i), name: 'Plan ' + i })),
          true,
        );
        await setup.open('commitments');
        await expect(editor.note).toHaveText('30 plans saved');
        await check('limit');
      });
    });
  }
}
