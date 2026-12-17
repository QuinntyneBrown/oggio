// Acceptance Test
// Traces to: L2-064, L2-178, L2-197, L2-305
// Description: Household sums up what the family likes, and the rows of Household and My Account sit where the design puts them.
import type { Personalisation } from '@oggio/api';
import type { Page } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test as base } from '../fixtures/app';
import { editHousehold } from '../fixtures/household';
import { freshChoices } from '../fixtures/personalisation';
import { test } from '../fixtures/pages';

const hidden = {
  id: 'e1',
  title: 'Swim',
  reason: 'once' as const,
  detail: 'Just this one',
  at: '2026-06-12T10:00:00Z',
};
const answer = (page: Page, view: Partial<Personalisation>) =>
  page.route('**/api/personalisation', (route) =>
    route.fulfill({ json: { ...freshChoices, ...view } }),
  );

for (const [view, words] of [
  [
    { level: { animals: 'love', nature: 'love', films: 'like' }, hidden: [hidden] },
    'Loves nature, animals · up to 25 min · 1 hidden',
  ],
  [{}, 'A bit of everything · up to 25 min'],
  [{ mode: 'only', only: ['films', 'nature'], travel: 40 }, 'Only films, nature · up to 40 min'],
  [{ mode: 'only' }, 'Nothing chosen yet · up to 25 min'],
] as const satisfies readonly (readonly [Partial<Personalisation>, string])[])
  test(`L2-305 Household reads "${words}"`, async ({ household, page }) => {
    await answer(page, view as Partial<Personalisation>);
    await editHousehold(page);
    const seen = page.getByRole('region', { name: 'What you see' });
    await expect(seen.getByRole('link', { name: `Personalisation ${words}` })).toHaveAttribute(
      'href',
      '/personalisation',
    );
    // It follows the answers but is not one of them.
    await expect(household.answers.getByRole('link')).toHaveCount(6);
  });

test('L2-305 the row keeps its general words when the choices cannot be read', async ({ page }) => {
  await page.route('**/api/personalisation', (route) => route.fulfill({ status: 500 }));
  const failed = page.waitForResponse('**/api/personalisation');
  await editHousehold(page);
  await failed;
  await expect(page.getByRole('link', { name: 'Personalisation What you’re into' })).toBeVisible();
});

test('L2-064 the rows meet the edges of their lines and the title grows', async ({
  household,
  page,
}) => {
  await answer(page, {});
  await editHousehold(page);
  for (const [width, size] of [
    [390, '32px'],
    [768, '42px'],
    [1280, '52px'],
  ] as const) {
    await page.setViewportSize({ width, height: 900 });
    await expect(household.headline).toHaveCSS('font-size', size);
    const list = (await household.answers.getByRole('list').first().boundingBox())!;
    const label = (await household.answers.getByText('You', { exact: true }).boundingBox())!;
    const link = (await household.rows.first().boundingBox())!;
    expect(Math.abs(label.x - list.x)).toBeLessThanOrEqual(1);
    expect(Math.round(link.x + link.width - (list.x + list.width))).toBe(12);
  }
});

base.describe('My Account', () => {
  base.use({ complete: true });

  base(
    'L2-178, L2-197 sections, device rows and the name follow the design',
    async ({ account, page }) => {
      await signedIn(page, maya);
      await page.route('**/api/account/sessions', (route) =>
        route.fulfill({
          json: {
            sessions: [
              {
                name: 'Chrome on Mac',
                kind: 'computer',
                place: 'Ottawa',
                lastActiveAt: '2026-06-02T12:00:00Z',
                current: true,
              },
            ],
          },
        }),
      );
      await account.open();
      const tag = page.getByText('This device', { exact: true });
      await expect(tag).toHaveCSS('border-radius', /^(9999|999)px$/);
      await expect(tag).not.toHaveCSS('background-color', 'rgba(0, 0, 0, 0)');
      for (const [width, size, gap] of [
        [390, '32px', 32],
        [768, '42px', 40],
        [1280, '52px', 40],
      ] as const) {
        await page.setViewportSize({ width, height: 900 });
        await expect(page.getByRole('heading', { level: 1 })).toHaveCSS('font-size', size);
        const signIn = (await page.getByRole('region', { name: 'Sign-in' }).boundingBox())!;
        const devices = (await page.getByRole('region', { name: 'Signed in on' }).boundingBox())!;
        expect(Math.round(devices.y - (signIn.y + signIn.height))).toBe(gap);
        const label = (await page
          .locator('main')
          .getByText('Personalisation', { exact: true })
          .boundingBox())!;
        expect(Math.abs(label.x - signIn.x)).toBeLessThanOrEqual(1);
      }
    },
  );
});
