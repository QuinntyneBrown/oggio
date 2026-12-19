// Acceptance Test
// Traces to: L2-085, L2-089, L2-235, L2-247
// Description: Every family control has a 44 by 44 px area of its own, clear of its neighbours.
import { expect, test } from '../fixtures/app';
import { openResults } from '../fixtures/events';
import { editHousehold, resumeSetup } from '../fixtures/household';
import { test as pages } from '../fixtures/pages';
import { expectFullTargets } from '../fixtures/targets';
import { openToday } from '../fixtures/today';

for (const width of [320, 390, 768, 1280]) {
  test.describe(`at ${width}px`, () => {
    test.use({ viewport: { width, height: 844 }, reducedMotion: 'reduce' });

    test('Welcome, privacy and public events', async ({ welcome, setup, explore }) => {
      await welcome.open();
      await expect(welcome.findEvents).toBeVisible();
      await expectFullTargets(welcome, 'Welcome', ['Find events', 'Browse public events']);
      await welcome.start();
      await expect(setup.answer).toBeVisible();
      await setup.privacy.privacy.filter({ visible: true }).click();
      await expect(setup.privacy.dialog).toBeVisible();
      await expectFullTargets(welcome, 'Privacy', ['Close', 'Cancel']);
      await openResults(explore);
      await expectFullTargets(explore, 'Explore', ['Area', 'Find events', 'Day', 'Free only']);
    });

    test('setup answers', async ({ setup, page }) => {
      for (const [key, named] of [
        ['about', ['Your first name', 'Continue', 'Just me']],
        ['partner', ['Painting', 'Science']],
        ['faith', ['Catholic', 'Skip this question']],
        ['location', ['City or postal code', 'Use my location']],
        ['driving', ["Furthest you'll drive"]],
      ] as const) {
        await page.unroute('**/api/household');
        await resumeSetup(page, key);
        await expect(setup.current).toBeVisible();
        await expectFullTargets(setup, key, [...named]);
      }
    });

    pages('Today and its message', async ({ today, page }) => {
      await openToday(page, 'default');
      await expect(today.heading('Dinosaur dig and Lego build')).toBeVisible();
      await expectFullTargets(today, 'Today', ['More for Animal tales storytime']);
      // The pick's menu holds the rest of its controls (L2-237).
      await today.openMenu('Animal tales storytime');
      await expectFullTargets(today, 'Today menu', ['Rephrase on this device', 'Save event']);
      await page.keyboard.press('Escape');
      await openToday(page, 'success');
      await expect(today.status.first()).toBeVisible();
      // Keyboard use adds room to scroll the last links clear of the message.
      await today.page.keyboard.press('Tab');
      await expectFullTargets(today, 'Today message', ['OK', 'Dismiss']);
    });

    test.describe('completed household', () => {
      test.use({ complete: true });

      test('week, month and search', async ({ ahead, page }) => {
        await page.route('**/api/discovery**', (route) =>
          route.fulfill({
            json: {
              asOf: '2026-07-11T08:00:00-04:00',
              days: Number(new URL(route.request().url()).searchParams.get('days')),
              travel: 'walk',
              travelLimit: 25,
              timeZone: 'America/Toronto',
              checkedCount: 2,
              events: ['Garden workshop', 'Piano concert'].map((title) => ({
                title,
                venue: 'Community centre',
                url: 'https://example.org/garden',
                start: '2026-07-11T14:00:00-04:00',
                end: '2026-07-11T15:15:00-04:00',
                minutes: 10,
                price: 0,
                category: 'Crafts',
                interests: [],
                provider: 'Toronto recreation',
                audience: 'All ages',
                minAge: 0,
                maxAge: 120,
                verifiedToday: true,
                confidence: 'Verified',
              })),
            },
          }),
        );
        await ahead.open();
        await expect(ahead.days).toHaveCount(7);
        await expectFullTargets(ahead, 'Next 7 days', [
          ...(width < 992 ? ['How sure?'] : []),
          'Find outings',
        ]);
        await ahead.month.click();
        await expect(ahead.picker.getByRole('button').first()).toBeVisible();
        const sunday = (await ahead.picker
          .getByRole('button', { name: /Sunday 12 July/ })
          .getAttribute('aria-label'))!;
        await expectFullTargets(ahead, 'Next 30 days', [
          'Find outings',
          sunday.slice(0, 50).trim(),
        ]);
        await ahead.button('Find outings').click();
        await expect(ahead.heading('Garden workshop')).toBeVisible();
        if (width < 768) await ahead.button('Filters').click();
        await page.getByRole('searchbox').fill('workshop');
        await expectFullTargets(ahead, 'Search', ['Free only', 'Filters', 'Clear filters']);
      });

      test('Household and the plan editor', async ({ household, plans, page }) => {
        await editHousehold(page);
        await expect(household.headline).toBeVisible();
        await expectFullTargets(household, 'Household', ['Delete everything', 'Auto']);
        await page.unroute('**/api/household');
        await plans.open();
        await expect(plans.empty).toBeVisible();
        await plans.add.click();
        await expect(plans.editor.activity).toBeVisible();
        await plans.editor.activity.fill('Swim team');
        await expect(plans.editor.every).toHaveValue('Saturday');
        await expectFullTargets(plans, 'Plan editor', [
          'Activity',
          'Everyone',
          'Where',
          'Every',
          'From',
          'Until',
          'Add plan',
        ]);
        await plans.editor.addPlan({ name: 'Swim team' });
        await expect(plans.message).toBeVisible();
        await plans.message.hover();
        await expectFullTargets(plans, 'Plans', [
          'Change Swim team',
          'Sitter date',
          'Record date',
          'See week',
          'Dismiss',
        ]);
      });
    });
  });
}
