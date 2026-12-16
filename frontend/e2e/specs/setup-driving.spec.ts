// Acceptance Test
// Traces to: L2-022, L2-023, L2-228
// Description: Choose cars and time together, check the model's range and save a single answer.
import { expect, test } from '../fixtures/app';
import { drivingSetup, reach } from '../fixtures/setup-driving';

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
        if (index >= 0) await expect(setup.travelTicks.nth(index)).toHaveCSS('font-weight', '700');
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
