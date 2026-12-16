// Acceptance Test
// Traces to: L2-022, L2-023, L2-228
// Description: Choose cars and time together, check the model's range and save a single answer.
import { expect, test } from '../fixtures/app';
import { drivingSetup } from '../fixtures/setup-driving';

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
