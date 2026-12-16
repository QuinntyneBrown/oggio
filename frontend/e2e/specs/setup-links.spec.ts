// Acceptance Test
// Traces to: L2-005, L2-006, L2-009, L2-230
// Description: Old links and unreached groups always lead to the saved group. Each home sees only its own groups.
import { signedIn } from '../fixtures/account';
import { day } from '../fixtures/day';
import { household } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';

const obsolete = [
  'name',
  'home',
  'partner-name',
  'partner-age',
  'partner-interests',
  'child1-name',
  'child1-age',
  'child1-interests',
  'child1-more',
  'cars',
  'travel',
  'drive',
];

for (const home of ['Just me', 'Me and a partner', 'Me and my kids', 'Me, a partner and kids']) {
  test('lists the applicable groups on Faith for ' + home, async ({ setup, page }, info) => {
    const state = household();
    const partner = home.includes('partner');
    const children = home.includes('kids');
    state.steps = state.steps
      .slice(0, state.steps.findIndex((s) => s.key === 'faith') + 1)
      .filter(
        (s) =>
          (partner || !s.key.startsWith('partner-')) && (children || !s.key.startsWith('child')),
      );
    state.steps[1].values = [home];
    state.steps.at(-1)!.values = null;
    state.next = 'faith';
    const sections = [
      'About you',
      ...(partner ? ['Your partner'] : []),
      ...(children ? ['Children'] : []),
      'Faith',
      'Where you live',
      'Getting about',
      'Weekly plans',
    ];
    const number = sections.indexOf('Faith') + 1;
    await page.route('**/api/household', (route) => route.fulfill({ json: state }));
    await page.setViewportSize({ width: 320, height: 680 });
    await page.emulateMedia({ colorScheme: children ? 'dark' : 'light' });
    await setup.open('faith');
    await expect(setup.question('Does your family follow a faith?')).toBeFocused();
    await expect(setup.text(number + '/' + sections.length)).toBeVisible();
    await expect(setup.progress).toHaveAccessibleName(
      'Question ' + number + ' of ' + sections.length,
    );
    expect(Number(await setup.progress.getAttribute('aria-valuenow'))).toBeCloseTo(
      (100 * number) / (sections.length + 1),
    );
    expect(await setup.accessibilityIssues()).toEqual([]);
    if (process.env['GROUP_REVIEW']) {
      await page.setViewportSize({ width: 320, height: 925 });
      await page.screenshot({ path: '../.cache/a05-mobile-' + info.testId + '.png' });
    }
    await page.setViewportSize({ width: 1280, height: 900 });
    await expect(setup.sectionList).toHaveCount(sections.length);
    for (const [i, section] of sections.entries())
      await expect(setup.sectionList.nth(i)).toContainText(section);
    await expect(setup.currentSection).toContainText('Faith');
    await expect(setup.count).toHaveText(number + ' of ' + sections.length);
    if (process.env['GROUP_REVIEW'])
      await page.screenshot({ path: '../.cache/a05-desktop-' + info.testId + '.png' });
    await setup.previous.press('Enter');
    await setup.waitFor(children ? 'children' : partner ? 'partner' : 'about');
  });
}

for (const next of ['faith', null]) {
  test('obsolete individual links return to ' + (next ?? 'Today'), async ({ page, setup }) => {
    const state = household();
    if (next) state.steps = state.steps.slice(0, state.steps.findIndex((s) => s.key === next) + 1);
    state.next = next;
    const writes: string[] = [];
    page.on('request', (r) => {
      if (r.method() === 'PUT') writes.push(r.url());
    });
    await page.route('**/api/household', (route) => route.fulfill({ json: state }));
    await page.route('**/api/today', (route) => route.fulfill({ json: day }));
    const expected = next ? '/setup/' + next : '/today';
    for (const key of [
      ...obsolete,
      'not-a-group',
      ...(next ? ['location', 'driving', 'commitments'] : []),
    ]) {
      await setup.open(key);
      await expect(page, key).toHaveURL(expected);
    }
    await setup.edit('partner-name');
    await expect(page).toHaveURL(expected);
    expect(writes).toEqual([]);
    await setup.open('about');
    await expect(setup.firstName).toHaveValue('Maya');
  });
}

test('the signed-in redirect resolves the same unfinished group as a stale link', async ({
  page,
  welcome,
  setup,
}) => {
  const state = household(true);
  state.next = 'driving';
  state.steps = state.steps.filter((s) => s.key !== 'commitments');
  await page.route('**/api/household', (route) => route.fulfill({ json: state }));
  await signedIn(page);
  await welcome.open();
  await expect(page).toHaveURL('/setup/driving');
  for (const auth of ['/sign-in', '/sign-up']) {
    await page.goto(auth);
    await expect(page).toHaveURL('/setup/driving');
  }
  for (const key of ['name', 'partner', 'children', 'commitments', 'travel']) {
    await setup.open(key);
    await expect(page).toHaveURL('/setup/driving');
  }
});
