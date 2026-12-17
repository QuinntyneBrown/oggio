// Acceptance Test
// Traces to: L2-007, L2-065, L2-224, L2-229
// Description: A group opened from Household looks like its mock, at each width, in both themes and in each state a family meets.
import { hold } from '../fixtures/announcements';
import { editGroups, household as family } from '../fixtures/household';
import { expectSameLook, openMock } from '../fixtures/looks';
import { expect, test } from '../fixtures/pages';
import { visualOptions } from '../fixtures/visual';
import type { HouseholdEditor } from '../pages/household';

test.use(visualOptions);

interface State {
  path: string;
  /** What the server answers to a save: a refusal, a failure or nothing yet. */
  reply?: { status: number; json: object } | 'none';
  act?: (edit: HouseholdEditor) => Promise<unknown>;
}

const interests: Record<string, string[]> = {
  'child1-interests': ['Dinosaurs', 'Lego', 'Swimming'],
  'child2-interests': ['Animals', 'Painting', 'Dancing'],
};
const save = (edit: HouseholdEditor) => edit.save.click();
const states: Record<string, State> = {
  default: { path: 'children' },
  about: { path: 'about' },
  partner: { path: 'partner' },
  'child-name': { path: 'children/1/name' },
  faith: { path: 'faith' },
  location: { path: 'location' },
  driving: { path: 'driving' },
  removes: { path: 'about', act: (edit) => edit.radio('Just me').check() },
  invalid: {
    path: 'about',
    act: async (edit) => {
      await edit.yourName.clear();
      await edit.yourName.blur();
    },
  },
  refused: {
    path: 'children',
    reply: { status: 400, json: { errors: { 'children[1].name': ['Enter just a first name.'] } } },
    act: async (edit) => {
      await edit.name.fill('Ada Rose');
      await edit.save.click();
      await expect(edit.summary).toBeFocused();
    },
  },
  error: {
    path: 'children',
    reply: { status: 503, json: {} },
    act: async (edit) => {
      await edit.save.click();
      await expect(edit.summary).toBeFocused();
    },
  },
  saving: { path: 'children', reply: 'none', act: save },
};

/** The answers of the family in the mocks. */
function answers() {
  const state = family();
  for (const step of state.steps) step.values = interests[step.key] ?? step.values;
  return state;
}

for (const [name, { path, reply, act }] of Object.entries(states))
  for (const theme of ['light', 'dark'] as const)
    test(`${name} looks like its mock in the ${theme} theme`, async ({
      page,
      context,
      household,
    }) => {
      await editGroups(page, answers());
      let release = () => {};
      if (reply === 'none') release = await hold(page, '**/api/steps/*', 'PUT');
      else if (reply) await page.route('**/api/steps/*', (route) => route.fulfill(reply));

      const mock = await context.newPage();
      for (const one of [page, mock]) await one.emulateMedia({ colorScheme: theme });
      await openMock(mock, 'pages/household-edit/' + name, theme);
      await page.goto('/household/edit/' + path);
      await expect(household.edit.title).toBeVisible();
      await act?.(household.edit);
      // At rest, without the pointer on a button or the focus in a field.
      await page.mouse.move(0, 0);
      await page.evaluate(() => (document.activeElement as HTMLElement).blur());
      for (const width of [390, 576, 768, 992, 1200, 1440]) {
        const size = { width, height: width < 768 ? 844 : 1000 };
        await Promise.all([page, mock].map((one) => one.setViewportSize(size)));
        const areas = ['main .page', 'main footer'];
        await expectSameLook(mock, page, areas, `${theme}, ${width} px`);
      }
      release();
    });

test('the actions end with the content and stay in reach at every width', async ({
  page,
  household,
}) => {
  await editGroups(page);
  const edit = household.edit;
  await household.row('Children Leo, 8 · Ada, 5').click();
  for (const width of [320, 390, 767, 768, 992, 1200, 1440, 1920]) {
    await page.setViewportSize({ width, height: 800 });
    const box = async (part: typeof edit.save) => (await part.boundingBox())!;
    const [cancel, done, others] = [
      await box(edit.cancel),
      await box(edit.save),
      await box(edit.panel),
    ];
    expect(cancel.y, `${width} px: one row`).toBe(done.y);
    expect(done.x, `${width} px: Cancel comes first`).toBe(cancel.x + cancel.width + 12);
    expect(done.x + done.width, `${width} px: the right edge`).toBeCloseTo(
      others.x + others.width,
      0,
    );
    if (width < 768) expect(cancel.x, `${width} px: the left edge`).toBeCloseTo(others.x, 0);
    else for (const part of [cancel, done]) expect(part.width).toBeGreaterThanOrEqual(220);
    const floor = width < 768 ? (await household.tabBar()).top : 800;
    expect(done.y + done.height, `${width} px: above the tabs`).toBeLessThan(floor);
  }
});

test('the other answers follow the order of the questions and keep long ones whole for a screen reader', async ({
  page,
  household,
}) => {
  await page.setViewportSize({ width: 1024, height: 768 });
  const state = answers();
  state.steps.find((step) => step.key === 'partner-interests')!.values = [
    'Live music',
    'Cooking',
    'Cycling',
    'Theatre',
    'Science',
    'Books',
  ];
  await editGroups(page, state);
  const edit = household.edit;
  await household.row('Where you live Ottawa').click();
  const partner = 'Partner Luca, 38 · Live music, Cooking, Cycling, Theatre, Science, Books';
  const rows = [
    'You Maya',
    partner,
    'Children Leo, 8 · Ada, 5',
    'Faith Catholic',
    'Getting about One car · up to 25 min',
  ];
  const links = edit.others.getByRole('link');
  await expect(links).toHaveCount(rows.length);
  for (const [index, row] of rows.entries()) {
    await expect(links.nth(index)).toHaveAccessibleName(row);
    // One line for the label and one for the answer, whatever its length.
    expect((await links.nth(index).boundingBox())!.height).toBeLessThan(80);
  }
  await edit.link(partner).press('Enter');
  await expect(page).toHaveURL('/household/edit/partner');
});

test('a notice names whose answers go, and leaves when they come back', async ({
  page,
  household,
}) => {
  const writes = await editGroups(page);
  const edit = household.edit;
  await household.row('You Maya').click();
  const notice = edit.main.getByRole('status').filter({ hasText: 'Saving removes' });
  await expect(notice).toHaveCount(0);
  for (const [choice, who] of [
    ['Just me', 'your partner and children'],
    ['Me and a partner', 'your children'],
    ['Me and my kids', 'your partner'],
  ]) {
    await edit.radio(choice).check();
    await expect(notice).toHaveText(
      `Saving removes the saved answers for ${who}. We’ll keep their weekly plans under Everyone.`,
    );
  }
  await edit.radio('Me, a partner and kids').check();
  await expect(notice).toHaveCount(0);
  expect(writes).toEqual([]);
});
