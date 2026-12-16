// Acceptance Test
// Traces to: L2-022, L2-023, L2-228
// Description: Choose cars and time together, check the model's range and save a single answer.
import { expect, test } from '../fixtures/app';
import { drivingSetup, reach, travelProof } from '../fixtures/setup-driving';

test('Getting about starts at one car and 25 minutes and saves both on Continue', async ({
  page,
  setup,
  welcome,
}) => {
  const writes = await drivingSetup(page);
  await welcome.open();
  await expect(welcome.stoppedAt('How do you get about?')).toBeVisible();
  await welcome.resume();
  await expect(setup.heading('How do you get about?')).toBeFocused();
  await expect(
    setup.text(
      "So we never pick something you can't reach, or that has you driving all afternoon.",
    ),
  ).toBeVisible();
  await expect(setup.choices('Cars in the household')).toBeVisible();
  await expect(setup.radio('One')).toBeChecked();
  await expect(setup.slider("Furthest you'll drive")).toHaveValue('25');
  expect(writes).toEqual([]);
  await setup.next();
  await expect(page).toHaveURL('/setup/commitments');
  expect(writes).toEqual([{ path: '/api/steps/driving', body: { cars: 1, minutes: 25 } }]);
});

for (const width of [320, 1280]) {
  test(
    'every keyboard increment and mode keeps the advertised reach at ' + width,
    async ({ page, setup }) => {
      await page.setViewportSize({ width, height: 844 });
      const writes = await drivingSetup(page);
      await setup.open('driving');
      const slider = setup.slider("Furthest you'll drive");
      await expect(slider).toHaveAttribute('min', '5');
      await expect(slider).toHaveAttribute('max', '60');
      await expect(slider).toHaveAttribute('step', '5');
      await expect(setup.travelValue).toHaveText('25 min');
      await expect(setup.travelTicks).toHaveText(['5 min', '15 min', '30 min', '45 min', '1 hr']);
      await page.evaluate(() => document.fonts.ready);
      expect(await setup.travelLayout()).toEqual({
        after: true,
        large: true,
        positions: [5, 15, 30, 45, 60],
        clear: true,
        quiet: true,
      });
      await slider.press('Home');
      await slider.press('ArrowLeft');
      for (const { minutes, driving } of reach) {
        if (minutes !== 5) await slider.press('ArrowRight');
        await expect(slider).toHaveValue(String(minutes));
        await expect(slider).toHaveAttribute('aria-valuetext', minutes + ' minutes');
        await expect(setup.travelValue).toHaveText(minutes + ' min');
        await expect(slider).toHaveAccessibleDescription(
          'About ' +
            driving +
            ' km each way. We also leave time to get back for your regular plans.',
        );
        const index = [5, 15, 30, 45, 60].indexOf(minutes);
        if (index >= 0) {
          await expect(setup.travelTicks.nth(index)).toHaveCSS('font-weight', '700');
          expect((await setup.travelLayout()).clear).toBe(true);
        }
      }
      await slider.press('ArrowRight');
      await expect(slider).toHaveValue('60');
      await slider.press('ArrowLeft');
      await setup.radio('One').press('ArrowLeft');
      await expect(setup.radio('None')).toBeChecked();
      const walking = setup.slider("Furthest you'll travel");
      await expect(walking).toHaveValue('55');
      await expect(walking).toHaveAccessibleDescription(
        "We'll stick to places you can walk to or reach by bus within 55 minutes.",
      );
      await setup.radio('Two or more').check();
      await expect(slider).toHaveValue('55');
      expect(writes).toEqual([]);
      await setup.next();
      await expect(page).toHaveURL('/setup/commitments');
      expect(writes).toEqual([{ path: '/api/steps/driving', body: { cars: 2, minutes: 55 } }]);
    },
  );
}

for (const [width, colorScheme, reducedMotion] of [
  [320, 'light', 'reduce'],
  [575, 'dark', 'reduce'],
  [576, 'light', 'reduce'],
  [767, 'dark', 'no-preference'],
  [768, 'light', 'no-preference'],
  [992, 'dark', 'reduce'],
  [1280, 'light', 'no-preference'],
] as const) {
  test.describe('Getting about at ' + width, () => {
    test.use({ viewport: { width, height: width < 576 ? 980 : 900 }, colorScheme, reducedMotion });
    test('choice layout and a live reach figure for both modes', async ({ page, setup }) => {
      await drivingSetup(page);
      await setup.open('driving');
      await expect(setup.radios).toHaveCount(3);
      for (const option of ['None', 'One', 'Two or more'])
        await expect(setup.radio(option)).toBeVisible();
      await page.evaluate(() => document.fonts.ready);
      const cards = await setup.carCards();
      expect(cards.map((c) => c.description)).toEqual([
        'Walk, bike or bus',
        'One driver at a time',
        'Can split up',
      ]);
      expect(cards.every((c) => c.visible === width >= 576)).toBe(true);
      expect(cards.map((c) => [c.wheels, c.cars])).toEqual([
        [2, 0],
        [0, 1],
        [0, 2],
      ]);
      expect(cards.map((c) => c.ink)).toEqual([false, true, false]);
      expect(new Set(cards.map((c) => c.top)).size).toBe(width < 576 ? 3 : 1);
      if (width < 576) expect(cards.map((c) => c.height)).toEqual([56, 56, 56]);
      if (width < 768) await expect(setup.reachFigure).toHaveCount(0);
      else {
        const drawing = await setup.reachDrawing();
        expect(drawing).toMatchObject({
          toRight: true,
          hidden: 'true',
          centre: true,
          dot: 5,
          filled: true,
          outer: 74,
          dashed: true,
          size: width >= 1200 ? 176 : width >= 992 ? 160 : 144,
          weight: '600',
          duration: reducedMotion === 'reduce' ? '0s' : '0.2s',
        });
        if (reducedMotion !== 'reduce') expect(drawing.property).toBe('r');
      }
      await travelProof(page, 'drive-' + width);
      for (const mode of ['driving', 'walking'] as const) {
        if (mode === 'walking') await setup.radio('None').check();
        expect(await setup.accessibilityIssues()).toEqual([]);
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
        if (width < 768) continue;
        await setup.slider().press('Home');
        for (const row of reach) {
          if (row.minutes !== 5) await setup.slider().press('ArrowRight');
          // Several consecutive walking times round to the same distance.
          await expect(setup.slider()).toHaveAttribute('aria-valuetext', row.minutes + ' minutes');
          const km = row[mode];
          await expect(setup.reachFigure).toHaveAccessibleName('Reach: about ' + km + ' km');
          await expect(setup.reachFigure).toHaveText('Home · ~' + km + ' km reach');
          expect((await setup.reachDrawing()).radius).toBeCloseTo(
            Math.max(10, (74 * row.minutes) / 60),
            3,
          );
          if (mode === 'driving')
            await expect(setup.slider()).toHaveAccessibleDescription(
              'About ' +
                km +
                ' km each way. We also leave time to get back for your regular plans.',
            );
          else
            await expect(setup.slider()).toHaveAccessibleDescription(
              "We'll stick to places you can walk to or reach by bus within " +
                row.minutes +
                ' minutes.',
            );
        }
        await expect.poll(async () => (await setup.reachDrawing()).displayed).toBeCloseTo(74, 2);
      }
      await travelProof(page, 'walk-' + width);
    });
  });
}

test('an older driving band survives an unchanged answer until the slider moves', async ({
  page,
  setup,
}) => {
  const writes = await drivingSetup(page, 'Two or more', 120);
  await setup.open('driving');
  await expect(setup.radio('Two or more')).toBeChecked();
  await expect(setup.travelValue).toHaveText('120 min');
  await expect(setup.slider()).toHaveValue('60');
  await expect(setup.slider()).toHaveAccessibleDescription(
    /Your saved limit stays until you move the slider\./,
  );
  await setup.next();
  await expect(page).toHaveURL('/setup/commitments');
  expect(writes[0].body).toEqual({ cars: 2, minutes: 120 });
  await setup.open('driving');
  await setup.slider().press('ArrowLeft');
  await expect(setup.travelValue).toHaveText('55 min');
  await setup.next();
  await expect(page).toHaveURL('/setup/commitments');
  expect(writes[1].body).toEqual({ cars: 2, minutes: 55 });
});
