// Acceptance Test
// Traces to: L2-001, L2-002, L2-003, L2-125, L2-156, L2-157, L2-158, L2-159, L2-166, L2-281
// Description: Welcome, Explore, sign-up and sign-in look like their mocks, at each width, in both themes and in each state a family meets.
import type { HomePick } from '@oggio/api';
import { serveEvents } from '../fixtures/events';
import { household } from '../fixtures/household';
import { expectSameLook, openMock } from '../fixtures/looks';
import { expect, test } from '../fixtures/pages';
import { visualOptions } from '../fixtures/visual';
import { SignInPage } from '../pages/sign-in';
import type { WelcomePage } from '../pages/welcome';

test.use(visualOptions);

/** The pick that the mocks feature. */
const pick: HomePick = {
  id: 'pick',
  title: 'Charlie Brown Christmas',
  date: '2026-12-19',
  when: '2:00 PM – 3:30 PM',
  location: 'Hugh’s Room Live, Toronto',
  cost: 'From $16.37',
  image: '/images/charlie-brown-christmas.jpg',
  alt: 'A jazz trio at Hugh’s Room Live',
  score: { number: 86 },
};
const reason = 'The 2023 reviews were about the old venue. We visited the new one in May.';

interface Visit {
  score?: HomePick['score'];
  /** Setup stopped at the question of faith. */
  stopped?: boolean;
  act?: (welcome: WelcomePage) => Promise<unknown>;
}

const visits: Record<string, Visit> = {
  default: {},
  reviewed: { score: { number: 88, reason } },
  resume: { stopped: true },
  error: {
    stopped: true,
    act: async (welcome) => {
      await welcome.startOver.click();
      await expect(welcome.alert).toBeVisible();
    },
  },
};

const signIns: Record<string, { path: string; serve?: Parameters<SignInPage['serve']>[0] }> = {
  'sign-up/default': { path: '/sign-up' },
  'sign-up/cancelled': { path: '/sign-up?state=cancelled' },
  'sign-in/default': { path: '/sign-in' },
  'sign-in/error': { path: '/sign-in?state=error' },
  'sign-in/no-account': {
    path: '/sign-in?state=no-account',
    serve: { pendingEmail: 'maya.rossi@gmail.com' },
  },
  'sign-in/unconfigured': { path: '/sign-in', serve: { configured: false } },
};

const widths = [390, 576, 768, 992, 1200, 1440];
const height = (width: number) => (width < 768 ? 844 : 1000);

for (const theme of ['light', 'dark'] as const) {
  for (const [name, { score = pick.score, stopped, act }] of Object.entries(visits))
    test(`Welcome, ${name}, looks like its mock in the ${theme} theme`, async ({
      page,
      context,
      welcome,
    }) => {
      const family = household();
      family.next = 'faith';
      await page.route('**/api/home-pick', (route) => route.fulfill({ json: { ...pick, score } }));
      await page.route('**/api/household', (route) => {
        if (route.request().method() === 'DELETE') return route.fulfill({ status: 503 });
        return route.fulfill(stopped ? { json: family } : { status: 401 });
      });
      const mock = await context.newPage();
      for (const one of [page, mock]) await one.emulateMedia({ colorScheme: theme });
      await openMock(mock, 'pages/welcome/' + name, theme);
      await welcome.open();
      await expect(welcome.featured).toBeVisible();
      await act?.(welcome);
      await page.mouse.move(0, 0);
      await page.evaluate(() => (document.activeElement as HTMLElement).blur());
      for (const width of widths) {
        const size = { width, height: height(width) };
        await Promise.all([page, mock].map((one) => one.setViewportSize(size)));
        await expectSameLook(mock, page, ['.landing'], `${theme}, ${width} px`);
      }
    });

  test(`Explore looks like its mock in the ${theme} theme`, async ({ page, context, explore }) => {
    await serveEvents(page);
    const mock = await context.newPage();
    for (const one of [page, mock]) await one.emulateMedia({ colorScheme: theme });
    await openMock(mock, 'pages/explore/default', theme);
    await explore.open();
    await expect(explore.area).toBeEnabled();
    await page.evaluate(() => (document.activeElement as HTMLElement).blur());
    for (const width of widths) {
      const size = { width, height: height(width) };
      await Promise.all([page, mock].map((one) => one.setViewportSize(size)));
      await expectSameLook(mock, page, ['header', 'main'], `${theme}, ${width} px`);
    }
  });

  for (const [name, { path, serve }] of Object.entries(signIns))
    test(`${name} looks like its mock in the ${theme} theme`, async ({ page, context }) => {
      const screen = new SignInPage(page);
      await screen.serve(serve);
      const mock = await context.newPage();
      for (const one of [page, mock]) await one.emulateMedia({ colorScheme: theme });
      await openMock(mock, 'pages/' + name, theme);
      await page.goto(path);
      await expect(name.endsWith('no-account') ? screen.accept : screen.lead).toBeVisible();
      await page.evaluate(() => (document.activeElement as HTMLElement).blur());
      for (const width of widths) {
        const size = { width, height: height(width) };
        await Promise.all([page, mock].map((one) => one.setViewportSize(size)));
        await expectSameLook(mock, page, ['.auth'], `${theme}, ${width} px`);
      }
    });
}
