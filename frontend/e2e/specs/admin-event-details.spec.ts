// Acceptance Test
// Traces to: L2-302, L2-303, L2-304
// Description: An editor can reach the form on a phone, save details, clear a field and recover from conflicts.
import { test, expect } from '../fixtures/admin';

test('edit optional details and keep unsaved changes after a conflict', async ({ events, api }) => {
  await events.open();
  await events.fit(320);
  await events.editDetails('Seashore safari');
  await expect(events.summary).toHaveAttribute('maxlength', '400');
  await events.setSummary('Bring a bucket.');
  await events.sellOut();
  await events.submitDetails();
  await expect(events.text('Details saved.')).toBeVisible();
  expect(api.details).toMatchObject({ status: 'sold-out', summary: 'Bring a bucket.' });
  await events.checkAccessibility();
  await events.setSummary('');
  await events.submitDetails();
  await expect.poll(() => api.details['summary']).toBe('');
  await expect(events.saveDetails).toBeEnabled();
  await events.setSummary('Meet on the shore.');
  api.staleDetails = true;
  await events.submitDetails();
  await expect(events.text('Someone changed this event. Reload before saving.')).toBeVisible();
  await expect(events.summary).toHaveValue('Meet on the shore.');
  await events.leaveDetails(false);
  await expect(events.summary).toBeVisible();
  await events.leaveDetails(true);
  await events.expectPath('/events');
});
