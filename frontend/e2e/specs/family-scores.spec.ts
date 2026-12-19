// Acceptance Test
// Traces to: L2-120, L2-125, L2-126
// Description: Families see each event's score with its verdict, and open what goes into it.
import { expect, test, type Page } from '@playwright/test';
import type { Day, ScoreBreakdown } from '@oggio/api';
import { appearances, expectReflow, setView } from '../fixtures/reflow';
import { openToday } from '../fixtures/today';
import { AheadPage } from '../pages/ahead';
import { EventScorePage } from '../pages/event-score';
import { PlansPage } from '../pages/plans';
import { TodayPage } from '../pages/today';
import { WelcomePage } from '../pages/welcome';

const reason = 'We visited the new pool in June.';
const factors = [
  ['What families say', 35, 94],
  ['Made for children', 25, 96],
  ['Value', 15, 88],
  ['Runs as listed', 15, 70],
  ['Easy to get to', 10, 50],
].map(([label, weight, rating]) => ({
  label: label as string,
  weight: weight as number,
  rating: rating as number,
  reason: `${label} reason.`,
}));
const reviewed: ScoreBreakdown = {
  number: 91,
  reason,
  sources: 23,
  updatedAt: '2026-06-13T08:00:00Z',
  factors,
};
const unrated: ScoreBreakdown = { number: null, sources: 3, updatedAt: null, factors: [] };

/** Gives the fixture's two picks a reviewed score and a New one. */
async function scored(page: Page) {
  await openToday(page, 'default');
  const today = JSON.parse(
    await page.evaluate(() => fetch('/api/today').then((r) => r.text())),
  ) as Day;
  today.picks[0].score = { number: 91, reason };
  today.picks[1].score = { number: null };
  await page.route('**/api/today', (route) => route.fulfill({ json: today }));
  await page.route('**/api/scores/story', (route) => route.fulfill({ json: reviewed }));
  await page.route('**/api/scores/dig', (route) => route.fulfill({ json: unrated }));
  await page.reload();
}

test.describe('scores on Today', () => {
  test.beforeEach(({ page }) => scored(page));

  test('shows the number and short word, the reviewed reason, and New', async ({ page }) => {
    const today = new TodayPage(page);
    const scores = new EventScorePage(page);
    const story = today.pick('Animal tales storytime');
    const score = scores.score(story, 'Oggio score 91, Family favourite');
    await expect(score).toHaveText('91');
    await expect(story.getByText('Favourite', { exact: true })).toBeVisible();
    // Who reviewed it, and why, wait behind the strip's ⋯ (L2-237).
    const menu = await today.openMenu('Animal tales storytime');
    await expect(menu.getByText('Reviewed by Oggio', { exact: true })).toBeVisible();
    await expect(menu.getByText(`“${reason}”`, { exact: true })).toBeVisible();
    await page.keyboard.press('Escape');
    const dig = today.pick('Dinosaur dig and Lego build');
    await expect(scores.score(dig, 'New: not enough to score yet')).toHaveText('New');
    const box = (await score.boundingBox())!;
    expect(box.width).toBeGreaterThanOrEqual(44);
    expect(box.height).toBeGreaterThanOrEqual(44);
  });

  test('opens from the short word as well as the number', async ({ page }) => {
    const scores = new EventScorePage(page);
    const story = new TodayPage(page).pick('Animal tales storytime');
    await scores.openFromWord(story, 'Favourite');
    await expect(scores.factors).toHaveCount(5);
  });

  test('opens the five weighted factors and returns focus', async ({ page }) => {
    const scores = new EventScorePage(page);
    const story = new TodayPage(page).pick('Animal tales storytime');
    const score = scores.score(story, 'Oggio score 91, Family favourite');
    await scores.openWithKey(score, 'Enter');
    await expect(scores.factors).toContainText(factors.map((f) => f.label));
    await expect(scores.factors.first()).toContainText('35% of the score');
    await expect(scores.factors.first()).toContainText('What families say reason.');
    await expect(scores.bar(94)).toBeVisible();
    await expect(scores.text('Family favourite')).toBeVisible();
    await expect(scores.text(reason)).toBeVisible();
    await expect(scores.text('The Oggio team set this number.')).toBeVisible();
    await expect(
      scores.text(
        'Reasons are written by AI from the sources, and checked when an admin reviews the score.',
      ),
    ).toBeVisible();
    await expect(scores.text('23 sources read · updated 13 June 2026')).toBeVisible();
    await scores.close();
    await expect(scores.breakdown).toBeHidden();
    await expect(score).toBeFocused();
    await scores.openWithKey(score, 'Space');
  });

  test('explains New without any factor ratings', async ({ page }) => {
    const scores = new EventScorePage(page);
    const dig = new TodayPage(page).pick('Dinosaur dig and Lego build');
    await scores.open(scores.score(dig, 'New: not enough to score yet'));
    await expect(scores.text('Not enough to score')).toBeVisible();
    await expect(
      scores.text('Too little evidence to be fair. We show “New”, never a guess.'),
    ).toBeVisible();
    await expect(scores.text('3 sources read · not scored yet')).toBeVisible();
    await expect(scores.factors).toHaveCount(0);
  });

  for (const [width, bottom] of [
    [375, true],
    [1024, false],
  ] as const) {
    test(`places the breakdown for a ${width} px screen`, async ({ page }) => {
      await page.setViewportSize({ width, height: 800 });
      const scores = new EventScorePage(page);
      const story = new TodayPage(page).pick('Animal tales storytime');
      await scores.open(scores.score(story, 'Oggio score 91, Family favourite'));
      await expect
        .poll(async () => {
          const box = (await scores.breakdown.locator('.dialog__panel').boundingBox())!;
          return Math.abs(box.y + box.height - 800) < 2;
        })
        .toBe(bottom);
    });
  }

  for (const appearance of appearances) {
    test(`keeps the score beside its title at 320 px in ${appearance.name}`, async ({ page }) => {
      await setView(page, { width: 320, height: 720 }, appearance);
      const today = new TodayPage(page);
      const scores = new EventScorePage(page);
      await expectReflow(today, 'Today with scores', {
        score: scores.score(
          today.pick('Animal tales storytime'),
          'Oggio score 91, Family favourite',
        ),
      });
    });
  }
});

for (const [number, verdict, shape] of [
  [85, 'Family favourite', 'favourite'],
  [84, 'Worth the trip', 'worth'],
  [60, 'Worth the trip', 'worth'],
  [59, 'Not for most', 'skip'],
] as const) {
  test(`gives ${number} the verdict ${verdict} and its own mark`, async ({ page }) => {
    await openToday(page, 'default');
    const today = JSON.parse(
      await page.evaluate(() => fetch('/api/today').then((r) => r.text())),
    ) as Day;
    today.picks[0].score = { number };
    await page.route('**/api/today', (route) => route.fulfill({ json: today }));
    await page.reload();
    const scores = new EventScorePage(page);
    const story = new TodayPage(page).pick('Animal tales storytime');
    const score = scores.score(story, `Oggio score ${number}, ${verdict}`);
    await expect(score).toBeVisible();
    await expect(scores.mark(score)).toHaveClass(`mark mark--${shape}`);
  });
}

test('shows markup in a reason as words', async ({ page }) => {
  await openToday(page, 'default');
  const today = JSON.parse(
    await page.evaluate(() => fetch('/api/today').then((r) => r.text())),
  ) as Day;
  const unsafe = '<img src=x onerror=alert(1)> seen in June.';
  today.picks[0].score = { number: 91, reason: unsafe };
  const detail = { ...reviewed, reason: unsafe, factors: [{ ...factors[0], reason: unsafe }] };
  await page.route('**/api/today', (route) => route.fulfill({ json: today }));
  await page.route('**/api/scores/story', (route) => route.fulfill({ json: detail }));
  await page.reload();
  const scores = new EventScorePage(page);
  const story = new TodayPage(page).pick('Animal tales storytime');
  await new TodayPage(page).openMenu('Animal tales storytime');
  await expect(story).toContainText(unsafe);
  await page.keyboard.press('Escape');
  await scores.open(scores.score(story, 'Oggio score 91, Family favourite'));
  await expect(scores.text(unsafe)).toHaveCount(2);
  // Only the factor's bar is an image. The reason added none.
  await expect(scores.images).toHaveCount(1);
});

test('shows no score on Plans', async ({ page }) => {
  await openToday(page, 'default');
  await page.route('**/api/commitments', (route) => route.fulfill({ json: [] }));
  await page.route('**/api/today/plans', (route) => route.fulfill({ json: [] }));
  const plans = new PlansPage(page);
  await plans.open();
  await expect(plans.main).toBeVisible();
  await expect(new EventScorePage(page).all).toHaveCount(0);
});

test('shows the mark and number only in Ahead', async ({ page }) => {
  await openToday(page, 'default');
  const read = async (days: number) =>
    JSON.parse(
      await page.evaluate((url) => fetch(url).then((r) => r.text()), `/api/forecast?days=${days}`),
    ) as Day[];
  const week = await read(7);
  const month = await read(30);
  week[0].picks[0].score = { number: 72, reason };
  month[0].picks[0].score = { number: null };
  await page.route('**/api/forecast?days=7', (route) => route.fulfill({ json: week }));
  await page.route('**/api/forecast?days=30', (route) => route.fulfill({ json: month }));
  const ahead = new AheadPage(page);
  await ahead.open();
  const scores = new EventScorePage(page);
  await expect(scores.score(ahead.list, 'Oggio score 72, Worth the trip')).toHaveText('72');
  await expect(ahead.list).not.toContainText(reason);
  await expect(ahead.list).not.toContainText('Worth it');
  await ahead.month.click();
  await expect(ahead.detail).toBeVisible();
  await expect(
    new EventScorePage(page).score(ahead.detail, 'New: not enough to score yet'),
  ).toHaveText('New');
});

test('shows the score of the featured pick on Welcome', async ({ page }) => {
  await page.route('**/api/household', (route) => route.fulfill({ status: 401 }));
  await page.route('**/api/home-pick', (route) => route.fulfill({ status: 204 }));
  const welcome = new WelcomePage(page);
  await welcome.open();
  const scores = new EventScorePage(page);
  await expect(scores.score(welcome.featured, 'New: not enough to score yet')).toHaveText('New');
});
