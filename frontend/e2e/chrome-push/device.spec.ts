// Acceptance Test
// Traces to: L2-185, L2-188, L2-191
// Description: Verify independent subscriptions in two temporary Chrome profiles on the real family host.
import { expect, test } from '../fixtures/chrome-push';

test('Chrome binds push to each browser and removes it on sign-out or opt-out', async ({
  account,
  second,
}) => {
  await account.open();
  for (const browser of [account, second]) {
    await expect(browser.notifications).toBeEnabled();
    await expect(browser.notifications).not.toBeChecked();
    expect(await browser.pushState()).toEqual({ worker: false, subscribed: false });
    expect(await browser.changeNotifications('PUT')).toBe(204);
    await expect(browser.notifications).toBeChecked();
    expect(await browser.pushState()).toEqual({ worker: true, subscribed: true });
  }
  await account.open();
  await expect(account.notifications).toBeChecked();
  await account.signOut.click();
  await expect.poll(async () => (await account.pushState()).subscribed).toBe(false);
  await second.open();
  await expect(second.notifications).toBeChecked();
  expect(await second.changeNotifications('DELETE')).toBe(204);
  await expect(second.notifications).not.toBeChecked();
  expect((await second.pushState()).subscribed).toBe(false);
});
