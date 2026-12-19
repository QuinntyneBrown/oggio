// Acceptance Test
// Traces to: L2-078, L2-089, L2-240
// Description: A message is a soft box in one of two sizes, red for a failure and violet for a warning, in both themes.
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';
import { day } from '../fixtures/day';
import { editGroups } from '../fixtures/household';
import { expectMessage } from '../fixtures/messages';
import { SignInPage } from '../pages/sign-in';

const violet = { light: 'rgb(101, 25, 201)', dark: 'rgb(232, 207, 255)' };
const red = { light: 'rgb(179, 38, 30)', dark: 'rgb(255, 140, 140)' };

for (const theme of ['light', 'dark'] as const)
  test.describe(theme, () => {
    test.use({ colorScheme: theme, complete: true });

    test('a failure in one sentence is one line', async ({ page }) => {
      const screen = new SignInPage(page);
      await screen.serve();
      await screen.open('sign-in', '?state=cancelled');
      await expectMessage(screen.alert, 'line', 'danger', theme);
    });

    test('a heading stands over what is safe, and the button below both', async ({
      page,
      account,
    }) => {
      const failed = { status: 'failed', requestedAt: '2026-06-13T13:42:00Z' };
      await signedIn(page, maya, (route) => route.fulfill({ json: { ...maya, export: failed } }));
      await account.open();
      await expectMessage(account.alert, 'heading', 'danger', theme);
      const heading = account.alert.getByText('We couldn’t send your file.', { exact: true });
      const text = account.alert.getByText('Nothing is lost.');
      await expect(heading).toHaveCSS('font-weight', '600');
      await expect(text).toHaveCSS('font-weight', '400');
      await expect(text).toHaveCSS('font-size', '15px');
      const words = (await text.boundingBox())!;
      const again = (await account.alert.getByRole('button').boundingBox())!;
      expect(again.x).toBeCloseTo(words.x, 0);
      expect(again.y).toBeGreaterThanOrEqual(words.y + words.height);
    });

    test('a warning about answers is violet and has no icon', async ({ page, household }) => {
      await editGroups(page);
      await page.goto('/household/edit/about');
      await household.edit.radio('Just me').check();
      const notice = household.edit.status.filter({ hasText: 'Saving removes' });
      await expectMessage(notice, 'line', 'warning', theme);
    });

    test.describe('on a pick', () => {
      // These answers are refusals, which the browser logs.
      test.use({ mocked: false });

      test('a failure and a clash are each a line under the add pill', async ({ page, today }) => {
        const picks = [
          { ...day.picks[0], id: 'a' },
          { ...day.picks[0], id: 'b', title: 'Outdoor games' },
        ];
        await page.route('**/api/household', (route) =>
          route.fulfill({ json: { next: null, steps: [{ key: 'name', values: ['Ada'] }] } }),
        );
        await page.route('**/api/today', (route) => route.fulfill({ json: { ...day, picks } }));
        const clashesWith = {
          title: 'Lunch',
          start: '2026-07-11T11:30:00-04:00',
          end: '2026-07-11T12:30:00-04:00',
        };
        await page.route('**/api/today/plans', (route) =>
          route.request().postDataJSON().eventId === 'a'
            ? route.fulfill({ status: 409, json: { clashesWith } })
            : route.fulfill({ status: 503 }),
        );
        await today.open();

        // On a slim strip both are one line under the add pill (L2-240).
        const clashes = today.planToggle('Splash morning');
        await clashes.click();
        const overlap = today
          .pick('Splash morning')
          .getByText('It overlaps Lunch, 11:30 AM – 12:30 PM.');
        await expect(overlap).toHaveCSS('color', violet[theme]);
        const icon = overlap.locator('xpath=..').locator('svg');
        await expect(icon).toHaveCSS('width', '14px');
        await expect(icon).toHaveCSS('stroke', violet[theme]);
        const note = (await overlap.boundingBox())!;
        const button = (await clashes.boundingBox())!;
        expect(note.y).toBeGreaterThanOrEqual(button.y + button.height);

        const again = today.planToggle('Outdoor games');
        await again.click();
        const failure = today.pick('Outdoor games').getByRole('alert');
        await expect(failure).toHaveText('Couldn’t add it to today’s plans. Please try again.');
        await expect(failure).toHaveCSS('color', red[theme]);
        const [box, above] = [(await failure.boundingBox())!, (await again.boundingBox())!];
        expect(box.y).toBeGreaterThanOrEqual(above.y + above.height);
      });
    });
  });
