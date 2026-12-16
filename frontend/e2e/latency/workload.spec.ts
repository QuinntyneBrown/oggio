// Acceptance Test
// Traces to: L2-097
// Description: Reopen a measured household against the published host after the four timed operations.
import { expect, test } from '../fixtures/latency';

test('the workload serves real picks, a month and the last saved answers', async ({
  measured,
  today,
  ahead,
  setup,
  plans,
}) => {
  await today.open();
  await expect(today.picks.first()).toContainText('Swim session');
  await ahead.open();
  await ahead.month.click();
  await expect.poll(async () => (await ahead.marks()).dates.length).toBe(30);
  await setup.open('about');
  await expect(setup.firstName).toHaveValue(measured.name);
  await plans.open();
  await plans.editor.change(measured.activity);
  await expect(plans.editor.activity).toHaveValue(measured.activity);
  await expect(plans.editor.where).toHaveValue(measured.where);
});
