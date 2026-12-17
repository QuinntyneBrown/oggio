// Acceptance Test
// Traces to: L2-007, L2-012, L2-013, L2-014, L2-015, L2-016, L2-017, L2-020, L2-022, L2-023, L2-227
// Description: Every question's answers look like their mock, at each width, in both themes and in each state a family meets.
import { expect, test } from '../fixtures/app';
import { answerLocation } from '../fixtures/geolocation';
import { household } from '../fixtures/household';
import { expectSameLook, openMock } from '../fixtures/looks';
import type { Group } from '../fixtures/setup-navigation';
import { visualOptions } from '../fixtures/visual';
import type { SetupPage } from '../pages/setup';

test.use(visualOptions);

interface State {
  group: Group;
  /** Saved answers that differ from the family of four. `null` is a question not answered yet. */
  saved?: Record<string, string[] | null>;
  device?: Parameters<typeof answerLocation>[1] | 'none';
  act?: (setup: SetupPage) => Promise<unknown>;
}

const interests = {
  'child1-interests': ['Dinosaurs', 'Lego', 'Swimming'],
  'child2-interests': ['Animals', 'Painting', 'Dancing'],
};
const ten = 'Leo 8 Ada 5 Max 2 Zoe 11 Eli 4 Mia 7 Sam 9 Ivy 3 Ben 12 Amy 6'.split(' ');
const places = { location: null };
const states: Record<string, State> = {
  'setup-about/default': { group: 'about' },
  'setup-about/invalid': {
    group: 'about',
    saved: { name: null, home: null },
    act: (setup) => setup.next(),
  },
  'setup-about/removes': { group: 'about', act: (setup) => setup.radio('Just me').check() },
  'setup-partner/default': { group: 'partner' },
  'setup-partner/empty': {
    group: 'partner',
    saved: { 'partner-name': null, 'partner-age': null, 'partner-interests': null },
  },
  'setup-children/default': { group: 'children', saved: interests },
  'setup-children/limit': {
    group: 'children',
    saved: Object.fromEntries(
      ten.flatMap((word, i) =>
        i % 2
          ? []
          : [
              [`child${i / 2 + 1}-name`, [word]],
              [`child${i / 2 + 1}-age`, [ten[i + 1]]],
              [`child${i / 2 + 1}-interests`, null],
            ],
      ),
    ),
  },
  'setup-faith/default': { group: 'faith' },
  'setup-faith/empty': { group: 'faith', saved: { faith: null } },
  'setup-location/default': {
    group: 'location',
    saved: places,
    act: (setup) => setup.place.fill('Ottawa'),
  },
  'setup-location/saved': { group: 'location' },
  'setup-location/locating': {
    group: 'location',
    saved: places,
    device: 'waiting',
    act: (setup) => setup.useMyLocation.click(),
  },
  'setup-location/located': {
    group: 'location',
    saved: places,
    device: 'found',
    act: async (setup) => {
      await setup.useMyLocation.click();
      await expect(setup.text('Found you near Ottawa')).toBeVisible();
    },
  },
  'setup-location/denied': {
    group: 'location',
    saved: places,
    device: 'denied',
    act: async (setup) => {
      await setup.useMyLocation.click();
      await expect(setup.alert).toBeVisible();
    },
  },
  'setup-location/unsupported': { group: 'location', saved: places, device: 'none' },
  'setup-driving/default': { group: 'driving' },
  'setup-driving/walk': { group: 'driving', saved: { cars: ['None'], travel: ['20'] } },
  'setup-driving/two': { group: 'driving', saved: { cars: ['Two or more'], travel: ['40'] } },
};

for (const [name, { group, saved = {}, device, act }] of Object.entries(states))
  for (const theme of ['light', 'dark'] as const)
    test(`${name} looks like its mock in the ${theme} theme`, async ({ page, context, setup }) => {
      const answers = household();
      for (const [key, values] of Object.entries(saved)) {
        const known = answers.steps.find((step) => step.key === key);
        if (known) known.values = values;
        else {
          const like = answers.steps.find((step) => step.key === key.replace(/\d+/, '1'))!;
          answers.steps.push({ ...like, key, values });
        }
      }
      await page.route('**/api/household', (route) =>
        route.fulfill({ json: { ...answers, next: group } }),
      );
      if (device === 'none')
        await page.addInitScript(() => Object.defineProperty(navigator, 'geolocation', {}));
      else if (device) await answerLocation(page, device);
      await page.route('**/api/location', (route) =>
        route.fulfill({ json: { placeName: 'Ottawa' } }),
      );

      const mock = await context.newPage();
      for (const one of [page, mock]) await one.emulateMedia({ colorScheme: theme });
      await openMock(mock, 'pages/' + name, theme);
      await setup.open(group);
      await expect(setup.current).toBeFocused();
      await act?.(setup);
      // At rest, without the pointer on a button or the focus in a field.
      await page.mouse.move(0, 0);
      await page.evaluate(() => (document.activeElement as HTMLElement).blur());
      for (const width of [390, 576, 768, 992, 1200, 1440]) {
        const size = { width, height: width < 768 ? 844 : 1000 };
        await Promise.all([page, mock].map((one) => one.setViewportSize(size)));
        const areas = ['.onboard__content', '.onboard__footer'];
        await expectSameLook(mock, page, areas, `${theme}, ${width} px`);
      }
    });
