// Acceptance Test
// Traces to: L2-010, L2-088, L2-224, L2-230
// Description: Hold each grouped write across repeated activation and recover the last step after an outage.
import { hold } from '../fixtures/announcements';
import { day } from '../fixtures/day';
import { household } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';

const weekly = {
  id: 'swim',
  name: 'Swimming',
  who: 'Leo',
  day: 'Tuesday',
  start: '16:00',
  end: '17:00',
  where: 'Pool',
};

for (const key of ['about', 'partner', 'children', 'faith', 'location', 'driving', 'commitments']) {
  test(
    key + ' keeps every answer read-only and sends one request while saving',
    async ({ setup, page }) => {
      const wide = ['partner', 'children', 'location'].includes(key);
      await page.setViewportSize({ width: wide ? 1280 : 320, height: 900 });
      await page.emulateMedia({ colorScheme: wide ? 'dark' : 'light', reducedMotion: 'reduce' });
      const writes: string[] = [];
      page.on('request', (request) => {
        const path = new URL(request.url()).pathname;
        if (path.startsWith('/api/steps/')) writes.push(request.method() + ' ' + path);
      });
      await page.route('**/api/household', (route) => route.fulfill({ json: household() }));
      await page.route('**/api/commitments', (route) => route.fulfill({ json: [weekly] }));
      const detail = 'Return to your current question.';
      await page.route('**/api/steps/*', (route) =>
        route.fulfill({ status: 400, json: { detail } }),
      );
      const release = await hold(page, '**/api/steps/*', 'PUT');
      await setup.open(key);
      const action = key === 'commitments' ? setup.finish : setup.continue;
      try {
        await expect(action).toBeEnabled();
        await action.press('Enter');
        await expect.poll(() => writes).toEqual(['PUT /api/steps/' + key]);
        await expect(setup.primary).toBeDisabled();
        await setup.repeatSubmit();
        await expect(setup.previous).toBeDisabled();
        await expect(setup.enabledControls).toHaveCount(0);
        await expect(setup.primary).toHaveAttribute('aria-busy', 'true');
        const label = key === 'commitments' ? 'Finishing…' : 'Saving…';
        await expect(setup.primary).toHaveText(label);
        await expect(setup.primary).toHaveAccessibleName(label);
        await expect(setup.primary).toBeInViewport({ ratio: 1 });
        await expect(setup.primary).not.toHaveCSS('color', 'rgba(0, 0, 0, 0)');
        expect(await setup.accessibilityIssues()).toEqual([]);
        if (process.env['RECOVERY_REVIEW'])
          await page.screenshot({
            path: '../.cache/recovery-saving-' + key + '.png',
            animations: 'disabled',
          });
        expect(writes).toHaveLength(1);
      } finally {
        release();
      }
      await expect(setup.alert).toHaveText(detail);
      await expect(action).toBeEnabled();
      await expect(setup.previous).toBeEnabled();
      expect(writes).toEqual(['PUT /api/steps/' + key]);
    },
  );
}

test('a failed finish keeps the saved week and the same empty group can be retried', async ({
  setup,
  page,
  today,
}) => {
  const writes: unknown[] = [];
  const state = household();
  state.next = 'commitments';
  await page.route('**/api/household', (route) => route.fulfill({ json: state }));
  await page.route('**/api/today', (route) => route.fulfill({ json: day }));
  await page.route('**/api/commitments', (route) => route.fulfill({ json: [weekly] }));
  await page.route('**/api/steps/commitments', (route) => {
    writes.push(route.request().postDataJSON());
    if (writes.length === 1) return route.abort();
    state.next = null;
    return route.fulfill({ json: { next: null } });
  });
  await setup.open('commitments');
  await setup.finish.press('Enter');
  await expect(setup.alert).toHaveText(
    'Couldn’t save. Please try again. Your answer is still here.',
    { useInnerText: true },
  );
  await expect(setup.alert).toBeFocused();
  await expect(setup.text('Swimming')).toBeVisible();
  await expect(setup.addPlan).toBeEnabled();
  await setup.finish.press('Enter');
  await expect(today.heading(day.picks[0].title)).toBeVisible();
  expect(writes).toEqual([{}, {}]);
});
