// Acceptance Test
// Traces to: L2-088
// Description: Admin announces loading, searches, uploads and failures once each.
import { expect, test } from '../fixtures/admin-announcements';
import { expectHeard, takeHeard } from '../fixtures/announcements';

test('announces loading, a failure, the retry and each search result once', async ({
  events,
  api,
}) => {
  await api.failNext('events');
  const failed = await api.hold('events');
  await events.open();
  await expectHeard(events, ['status: Loading events']);
  failed();
  await expectHeard(events, [/^alert: Couldn’t load events\./]);
  const loaded = await api.hold('events');
  await events.retry();
  await expectHeard(events, ['status: Loading events']);
  await expect(events.title).toBeFocused();
  loaded();
  await expect(events.row('Lantern parade')).toBeVisible();
  await events.search('Lantern');
  await expectHeard(events, ['status: 1 event found']);
  await events.search('zebra');
  await expectHeard(events, ['status: No events found']);
  await events.clear();
  await events.select('Drafts');
  await expectHeard(events, ['status: 1 event found']);
});

test('the home page list announces each search result once', async ({ home }) => {
  await home.open();
  await expect(home.liveChoice).toBeVisible();
  await expectHeard(home, [/^status: Loading events/, 'live: Live now']);
  await home.search('Lantern');
  await expectHeard(home, ['status: 1 event found']);
  await home.search('zebra');
  await expectHeard(home, ['status: No events found']);
});

test('an upload announces progress, its failure, the retry and the total once each', async ({
  images,
  api,
  picture,
}) => {
  const { upload } = images;
  await images.visit('lanterns');
  await expect(images.empty).toBeVisible();
  await expectHeard(images, ['status: Loading events']);
  await images.startUpload();
  await upload.choose(await picture('park.jpg'));
  await expect(upload.add).toBeEnabled();
  await api.failNext('events/lanterns/images');
  const refused = await api.hold('events/lanterns/images');
  await upload.submit();
  await expectHeard(images, ['status: Please wait…']);
  refused();
  await expectHeard(images, [/^log: park\.jpg: /]);
  const accepted = await api.hold('events/lanterns/images');
  await upload.retryByKeyboard('park.jpg');
  await expectHeard(images, ['status: Please wait…']);
  accepted();
  await expect(upload.dialog).toBeHidden();
  await expect(images.notice).toContainText('1 image added.');
  const heard = await takeHeard(images);
  expect(heard.filter((words) => words.includes('added'))).toEqual([
    expect.stringMatching(/^status: 1 image added\./),
  ]);
  expect(heard.filter((words) => words.includes('need'))).toHaveLength(1);
});

test('sending an invitation again announces progress and the result once each', async ({
  accounts,
  api,
}) => {
  await accounts.open();
  await accounts.startInvitation();
  await accounts.enterEmail('new@example.org');
  await accounts.sendInvitation();
  await expect(accounts.notice).toContainText('Invite sent');
  await takeHeard(accounts);
  const sent = await api.hold('admins/**');
  await accounts.resendInvitation('new@example.org');
  await expectHeard(accounts, ['status: Please wait…']);
  sent();
  await expectHeard(accounts, [/^status: Invite sent again\./]);
});
