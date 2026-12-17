// Acceptance Test
// Traces to: L2-078, L2-085
// Description: Setup's question headings follow the four specified sizes and wrap in full. Changing an
// answer from Household keeps its own title clear of a long name.
import { expect, test } from '../fixtures/app';
import { editHousehold, household, resumeSetup } from '../fixtures/household';
import type { SetupPage } from '../pages/setup';

/** Both sides of each breakpoint, from the smallest supported phone to a wide screen. */
const sizes = [
  [320, 28],
  [390, 28],
  [575, 28],
  [576, 32],
  [767, 32],
  [768, 40],
  [1199, 40],
  [1200, 44],
  [1440, 44],
] as const;

async function checkSizes(setup: SetupPage, wraps: boolean) {
  for (const [width, size] of sizes) {
    await setup.page.setViewportSize({ width, height: 900 });
    const layout = await setup.questionLayout();
    expect({ width, size: layout.size, problems: layout.problems }).toEqual({
      width,
      size,
      problems: [],
    });
    if (wraps) expect(layout.lines, `lines at ${width}px`).toBeGreaterThan(1);
  }
}

for (const [key, heading] of [
  ['partner', 'Tell us about your partner'],
  ['children', 'And the children?'],
  ['faith', 'Does your family follow a faith?'],
  ['driving', 'How do you get about?'],
] as const) {
  test('sizes the ' + key + ' question throughout first-time setup', async ({ setup, page }) => {
    await resumeSetup(page, key);
    await expect(setup.title).toHaveText(heading);
    await expect(setup.progress).toBeVisible();
    await checkSizes(setup, false);
  });
}

test('a long supplied question wraps without covering its answers', async ({ setup, page }) => {
  const state = household();
  const long =
    'Does your family follow a faith or celebrate any of these religious traditions together throughout the year?';
  state.steps.find((s) => s.key === 'faith')!.question = long;
  state.next = 'faith';
  await page.route('**/api/household', (route) => route.fulfill({ json: state }));
  await setup.open('faith');
  await expect(setup.title).toHaveText(long);
  await checkSizes(setup, true);
});

test('the Household form keeps a long name and its fields clear of the heading', async ({
  household: screen,
  page,
}) => {
  const state = household();
  const name = 'Bartholomew-Alexander';
  state.steps.find((s) => s.key === 'partner-name')!.values = [name];
  const changes = await editHousehold(page, state);
  await screen.row('Partner ' + name + ', 38 · Live music, Cooking, Cycling').press('Enter');
  for (const [width] of sizes) {
    await page.setViewportSize({ width, height: 900 });
    await expect(screen.edit.title).toHaveAccessibleName(/Partner$/);
    await expect(screen.edit.age).toHaveAccessibleName('How old is ' + name + '?');
    const title = (await screen.edit.title.boundingBox())!;
    const field = (await screen.edit.name.boundingBox())!;
    expect(field.y).toBeGreaterThanOrEqual(title.y + title.height);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  }
  expect(changes).toEqual([]);
});
