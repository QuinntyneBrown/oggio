// Acceptance Test
// Traces to: L2-369, L2-368, L2-001, L2-113, L2-114, L2-115, L2-116, L2-117, L2-118, L2-119, L2-143, L2-144, L2-145, L2-146, L2-150, L2-248, L2-249, L2-251
// Description: Sign in, grant access, publish a photo and verify the public listing against SQLite.
import { resolve } from 'node:path';
import { expect, test } from '../fixtures/admin-pages';

test('uses the admin session on reload and loses access after signing out', async ({
  signIn,
  shell,
}) => {
  await shell.open('/admins');
  await signIn.expectPath('/sign-in');
  await signIn.continueWithGoogle();
  await shell.expectPath('/events');
  await expect(shell.account).toHaveAccessibleName(/owner@example.org/);
  await shell.reload();
  await expect(shell.title).toHaveText('Events');
  await shell.openAccount();
  await shell.signOut();
  await signIn.expectPath('/sign-in?state=signed-out');
  await shell.open('/admins');
  await signIn.expectPath('/sign-in');
});

test('keeps direct links, private data and sessions on their own site', async ({
  signIn,
  shell,
  events,
  welcome,
  setup,
}) => {
  // A family session gives no access to Admin, and a direct link asks for sign-in.
  await welcome.open();
  await welcome.start();
  await expect.poll(() => setup.apiStatus('/api/household')).toBe(200);
  for (const path of [
    '/events',
    '/events/unknown/images',
    '/carousels',
    '/carousels/new',
    '/carousels/unknown',
    '/home-page',
    '/admins',
  ]) {
    await shell.open(path);
    await signIn.expectPath('/sign-in');
    await expect(signIn.google).toBeEnabled();
    await expect(shell.navigation).toHaveCount(0);
  }
  expect(await signIn.apiStatus('/api/admin/events')).toBe(401);
  expect(await signIn.apiStatus('/api/admin/carousels')).toBe(401);

  // An admin session gives no access from the family site.
  await signIn.continueWithGoogle();
  await expect(events.rows).not.toHaveCount(0);
  expect(await shell.apiStatus('/api/admin/events')).toBe(200);
  expect(await shell.apiStatus('/api/household')).toBe(404);
  expect(await shell.apiStatus('/api/home-pick')).toBeLessThan(300);
  await welcome.open('/admins');
  await expect(setup.title).toBeVisible();
  await expect(shell.navigation).toHaveCount(0);
  await expect(shell.badge).toHaveCount(0);
  for (const path of ['session', 'events', 'admins', 'carousels']) {
    expect(await welcome.apiStatus('/api/admin/' + path)).toBe(404);
  }
});

for (const kind of ['Hand-picked', 'Automatic', 'Personal']) {
  test(`persists a draft across reload and navigation (${kind})`, async ({
    signIn,
    shell,
    carousels,
    picker,
    home,
  }) => {
    await signIn.visit();
    await signIn.continueWithGoogle();
    await shell.navigate('Carousels');
    await carousels.start();
    await carousels.choose(kind);
    if (kind === 'Hand-picked') {
      await carousels.openPicker();
      await picker.act('Query');
      await picker.run('title ~ "Swimming"');
      await picker.act('Save search');
      await picker.nameSearch('Pools');
      await picker.act('Save');
      await carousels.tick('Swimming');
      await carousels.apply(1);
      await expect(carousels.preview).toContainText('Swimming');
    }
    if (kind === 'Automatic') {
      await carousels.setRule('Free');
      await expect(carousels.preview).toContainText('Swimming');
    }
    if (kind === 'Personal') await carousels.setSignal('Good fits');
    const title = kind + ' outings';
    await carousels.rename(title);
    await carousels.saveNew();
    await expect(shell.title).toHaveText(title);
    await carousels.expectSavedUrl();
    await shell.reload();
    await expect(shell.current).toHaveText('Carousels');
    await expect(carousels.name).toHaveValue(title);
    await carousels.annotate('Near the pool');
    await carousels.save();
    await expect(carousels.text('Changes saved.')).toBeVisible();
    await shell.navigate('Carousels');
    await carousels.edit(title);
    await expect(carousels.note).toHaveValue('Near the pool');
    if (kind === 'Hand-picked') {
      await expect(carousels.preview).toContainText('Swimming');
      await expect(carousels.preview).toContainText('Visibility rules off');
      await shell.navigate('Carousels');
      await carousels.pick(title, 'Publish');
      await expect(carousels.dialog).toContainText('All published matches');
      await carousels.confirm('Put it live');
      await expect(carousels.row(title)).toContainText('Live');
      await expect(carousels.row(title)).not.toContainText('3 needed');
      await shell.navigate('Home page');
      await picker.start();
      await picker.act('Saved searches');
      await picker.use('Pools');
      await expect(picker.option('Swimming')).toBeDisabled();
      await picker.act('Cancel');
      await expect(home.liveChoice).toContainText('Charlie Brown Christmas');
    }
  });
}

test('persists and cancels a pending invitation without emailing anyone', async ({
  signIn,
  accounts,
}) => {
  await signIn.visit();
  await signIn.continueWithGoogle();
  await signIn.expectPath('/events');
  await accounts.open();
  await accounts.startInvitation();
  await accounts.enterEmail('editor@example.org');
  await accounts.grantAccess();
  await expect(accounts.notice).toContainText('Access granted');
  await accounts.reload();
  await expect(accounts.member('editor@example.org')).toContainText('Invited');
  await accounts.cancelInvitation('editor@example.org');
  await expect(accounts.notice).toContainText('Invitation cancelled');
  await accounts.reload();
  await expect(accounts.member('owner@example.org')).toBeVisible();
  await expect(accounts.member('editor@example.org')).toHaveCount(0);
});

test('previews the original concert exactly as Welcome shows it before any selection', async ({
  signIn,
  home,
  welcome,
}) => {
  await signIn.visit();
  await signIn.continueWithGoogle();
  await signIn.expectPath('/events');
  await home.open();
  await expect(home.live).toBeVisible();
  const preview = await home.details();
  expect(preview.title).toBe('Charlie Brown Christmas');
  await home.switchPreview('Phone');
  expect(await home.details()).toEqual(preview);
  await welcome.open();
  await expect(welcome.heading(preview.title)).toBeVisible();
  expect(await welcome.details()).toEqual(preview);
  await expect(welcome.photo).toHaveAttribute('src', /^\/images\/charlie-brown-christmas/);
  await expect.poll(() => welcome.photoWidth()).toBeGreaterThan(0);
});

test('publishes an uploaded cover to Welcome and updates its description across origins', async ({
  signIn,
  events,
  images,
  home,
  picker,
  welcome,
  shell,
}) => {
  const title = 'Swimming';
  const alt = 'A family arrives for a swim';
  await signIn.visit();
  await signIn.continueWithGoogle();
  await events.openGallery(title);
  await expect(images.empty).toBeVisible();
  await images.startUpload();
  await images.upload.choose(resolve('../docs/videos/assets/wide-ahead-default.png'));
  await images.upload.submit();
  await images.choose('Image 1 without alt text');
  await images.editAlt(alt);
  await images.saveAlt();
  await expect(images.photo(alt)).toContainText('Cover');
  await shell.navigate('Home page');
  await picker.start();
  await picker.choose(title);
  await picker.act('Preview event');
  await expect(home.previewTitle).toHaveText(title);
  const preview = await home.details();
  await home.review(title);
  await expect(home.confirmation).toContainText('Charlie Brown Christmas');
  await home.publish.accept();
  await expect(home.status).toContainText('Visitors see Swimming now');
  await welcome.open();
  await expect(welcome.heading(title)).toBeVisible();
  expect(await welcome.details()).toEqual(preview);
  await expect(welcome.photo).toHaveAttribute('src', /^\/api\/home-pick\/photo\//);
  await expect(welcome.photo).toHaveAttribute('alt', alt);
  await expect.poll(() => welcome.photoWidth()).toBeGreaterThan(0);
  await events.open();
  await events.openGallery(title);
  await images.choose(alt);
  await images.editAlt('Children at the pool');
  await images.saveAlt();
  await expect(images.photo('Children at the pool')).toContainText('Cover');
  await shell.openAccount();
  await shell.signOut();
  await signIn.expectPath('/sign-in?state=signed-out');
  await welcome.open();
  await expect(welcome.heading(title)).toBeVisible();
  await expect(welcome.photo).toHaveAttribute('alt', 'Children at the pool');
  await expect.poll(() => welcome.photoWidth()).toBeGreaterThan(0);
});

test('keeps the previous pick after Discard and a failure, then returns to the concert from Events', async ({
  signIn,
  events,
  home,
  welcome,
  shell,
  failNextPublish,
}) => {
  const concert = 'Charlie Brown Christmas';
  await signIn.visit();
  await signIn.continueWithGoogle();
  await signIn.expectPath('/events');
  await home.open();
  await home.select(concert);
  await expect(home.staged).toBeVisible();
  await home.discard();
  await expect(home.previewTitle).toHaveText('Swimming');
  await welcome.open();
  await expect(welcome.heading('Swimming')).toBeVisible();

  await events.open();
  await events.review(concert);
  await failNextPublish();
  await events.publish.accept();
  await expect(events.publish.error).toContainText('Couldn’t save your changes');
  await events.publish.cancel();
  await expect(events.homeMarker('Swimming')).toBeVisible();
  await welcome.open();
  await expect(welcome.heading('Swimming')).toBeVisible();

  await events.open();
  await events.review(concert);
  await events.publish.accept();
  await expect(events.status).toContainText('Home page updated');
  await expect(events.homeMarker(concert)).toBeVisible();
  await events.viewLive();
  await expect(home.live).toBeVisible();
  const preview = await home.details();
  await shell.openAccount();
  await shell.signOut();
  await signIn.expectPath('/sign-in?state=signed-out');
  await welcome.open();
  await expect(welcome.heading(concert)).toBeVisible();
  expect(await welcome.details()).toEqual(preview);
  await expect(welcome.photo).toHaveAttribute('src', /^\/images\/charlie-brown-christmas/);
  await expect.poll(() => welcome.photoWidth()).toBeGreaterThan(0);
});

test('stores a manual event draft and publishes its uploaded cover', async ({ signIn, editor }) => {
  await signIn.visit();
  await signIn.continueWithGoogle();
  await editor.start();
  await editor.enter('Title', 'Saturday swim club');
  await editor.complete('Swimming');
  await editor.upload(resolve('../docs/videos/assets/wide-ahead-default.png'));
  await editor.enter('Alt text', 'Saturday schedule');
  await editor.act('Save draft');
  await expect(editor.savedMessage).toBeVisible();
  await editor.reload();
  await expect(editor.inputNamed('Alt text')).toHaveValue('Saturday schedule');
  await editor.act('Publish');
  await expect(editor.publicPage).toHaveAttribute(
    'href',
    /^https:\/\/oggio.ca\/e\/saturday-swim-club-/,
  );
});
