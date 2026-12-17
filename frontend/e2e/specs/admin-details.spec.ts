// Acceptance Test
// Traces to: L2-303
// Description: Add, change and clear the optional details of an event, with character counts, field errors, protection from someone else's save and a question before unsaved changes are lost.
import { expect, test } from '../fixtures/admin';
import type { AdminServer } from '../fixtures/admin-api';
import { appearances } from '../fixtures/reflow';

/** The details Tom added to the seashore safari. */
function stored(api: AdminServer) {
  api.details.set('seashore', {
    version: 'v1',
    changedBy: 'Tom Okafor',
    changedAt: '2026-06-12T15:00:00Z',
    details: {
      summary:
        'Wade into the rock pools at Hove Lagoon with a Sea Life Trust guide and find crabs, anemones and blennies.',
      about: [
        'A guide meets families by the lagoon café.',
        'Everything goes back where it was found.',
      ],
      goodToKnow: ['Wear wellies or old trainers.', 'Nets and buckets are provided.'],
      ages: 'Ages 4–11, with a grown-up',
      gettingThere: {
        car: 'Pay-and-display on Kingsway.',
        transit: 'Buses 1, 6 and 49 stop here.',
      },
      status: 'sold-out',
    },
  });
}

test('opens Details from the event menu and from the event tabs', async ({
  events,
  images,
  detailsPage,
}) => {
  await events.open();
  await events.openMenu('Seashore safari');
  await events.detailsAction();
  await events.expectPath('/events/seashore/details');
  await expect(detailsPage.title).toHaveText('Seashore safari');
  await expect(detailsPage.title).toBeFocused();
  await expect(detailsPage.detailsTab).toHaveAttribute('aria-current', 'page');

  await images.open('/events/seashore/images');
  await detailsPage.showDetails();
  await detailsPage.expectPath('/events/seashore/details');
});

test('shows every field as stored, with what remains and where it appears', async ({
  detailsPage,
  api,
}) => {
  stored(api);
  const release = await api.hold('events/seashore/details');
  await detailsPage.open();
  await expect(detailsPage.status).toHaveText('Loading…');
  await expect(detailsPage.skeletons).toHaveCount(6);
  release();

  await expect(detailsPage.title).toHaveText('Seashore safari');
  await expect(detailsPage.facts).toHaveText('Sat 13 Jun · 10:00 AM – 11:00 AM · Hove Lagoon');
  await expect(detailsPage.publicLink).toHaveAttribute('href', 'https://oggio.ca/e/seashore');
  await expect(detailsPage.publicLink).toHaveAttribute('target', '_blank');
  await expect(detailsPage.publicLink).toHaveAccessibleName('View event page (opens in a new tab)');

  await expect(detailsPage.field('Summary')).toHaveValue(/^Wade into the rock pools/);
  await expect(detailsPage.counter('Summary')).toHaveText('94 characters left');
  await expect(detailsPage.field('Summary')).toHaveAccessibleDescription(
    'Shows under the title on the event page, and as the description when the link is shared.',
  );
  await expect(detailsPage.field('About')).toHaveValue(
    'A guide meets families by the lagoon café.\nEverything goes back where it was found.',
  );
  // The count is for the longest paragraph.
  await expect(detailsPage.counter('About')).toHaveText('558 characters left');
  await expect(detailsPage.field('Good to know')).toHaveValue(
    'Wear wellies or old trainers.\nNets and buckets are provided.',
  );
  await expect(detailsPage.counter('Good to know')).toHaveText('50 characters left');
  await expect(detailsPage.field('Ages')).toHaveValue('Ages 4–11, with a grown-up');
  await expect(detailsPage.counter('Ages')).toHaveText('14 characters left');
  for (const empty of ['Price note', 'Address', 'Organiser', 'By bike', 'On foot'] as const)
    await expect(detailsPage.field(empty)).toHaveValue('');
  await expect(detailsPage.counter('Price note')).toHaveText('120 characters left');
  await expect(detailsPage.counter('Organiser')).toHaveText('80 characters left');
  await expect(detailsPage.ways).toHaveCount(4);
  await expect(detailsPage.field('By car')).toHaveValue('Pay-and-display on Kingsway.');
  await expect(detailsPage.field('By car')).toHaveAccessibleDescription(
    'Shows under “Getting there”.',
  );
  await expect(detailsPage.statusField).toHaveValue('sold-out');
  await expect(detailsPage.statusOptions).toHaveText([
    'Running as listed',
    'Sold out',
    'Cancelled',
  ]);
  await expect(detailsPage.changed).toHaveText('Last changed by Tom Okafor, 12 June');
  await expect(detailsPage.heading('On the event page')).toBeVisible();
  await detailsPage.checkAccessibility();

  await detailsPage.open('print');
  await expect(detailsPage.changed).toHaveText('Nothing added yet');
  await expect(detailsPage.field('Summary')).toHaveValue('');
  await expect(detailsPage.counter('Summary')).toHaveText('200 characters left');
  await expect(detailsPage.counter('About')).toHaveText('600 characters left');
  await expect(detailsPage.statusField).toHaveValue('');
});

test('saves what changed, removes what was emptied and says so', async ({ detailsPage, api }) => {
  stored(api);
  await detailsPage.open();
  await detailsPage.write('On foot', '  Ten minutes along the promenade from Hove station.  ');
  await expect(detailsPage.counter('On foot')).toHaveText('70 characters left');
  await expect(detailsPage.changed).toHaveText(
    'Unsaved changes · Last changed by Tom Okafor, 12 June',
  );
  await detailsPage.write('Ages', '');
  await detailsPage.write('By car', '');
  await detailsPage.write('By transit', '');
  await detailsPage.write('Good to know', 'Wear wellies.\n\n  Bring a towel.  \n');
  await detailsPage.choose('Running as listed');

  const release = await api.hold('events/seashore/details');
  await detailsPage.save();
  await expect(detailsPage.form).toHaveAttribute('aria-busy', 'true');
  await expect(detailsPage.field('Summary')).toHaveAttribute('readonly');
  await expect(detailsPage.statusField).toBeDisabled();
  await expect(detailsPage.saveButton).toBeDisabled();
  release();

  await expect(detailsPage.text('Details saved')).toBeVisible();
  await expect(detailsPage.changed).toHaveText('Last changed by Priya Shah, just now');
  await expect(detailsPage.form).not.toHaveAttribute('aria-busy');
  expect(api.detailSaves).toEqual([
    {
      summary:
        'Wade into the rock pools at Hove Lagoon with a Sea Life Trust guide and find crabs, anemones and blennies.',
      about: [
        'A guide meets families by the lagoon café.',
        'Everything goes back where it was found.',
      ],
      goodToKnow: ['Wear wellies.', 'Bring a towel.'],
      ages: null,
      priceNote: null,
      address: null,
      organiser: null,
      gettingThere: { walk: 'Ten minutes along the promenade from Hove station.' },
      status: null,
    },
  ]);
  expect(api.details.get('seashore')!.details).not.toHaveProperty('ages');

  // The saved page is the new starting point: leaving asks nothing, and a second save works.
  await detailsPage.write('Organiser', 'Sussex Wildlife Trust');
  await detailsPage.save();
  await expect(detailsPage.changed).toHaveText('Last changed by Priya Shah, just now');
  expect(api.detailSaves[1]).toMatchObject({ organiser: 'Sussex Wildlife Trust' });
  await detailsPage.leave();
  await detailsPage.expectPath('/events');
});

test('refuses a field over its limit or holding a web address, and names each', async ({
  detailsPage,
  api,
}) => {
  stored(api);
  await detailsPage.open();
  await detailsPage.write('Summary', 'a'.repeat(229));
  await expect(detailsPage.counter('Summary')).toHaveText('29 characters over');
  await detailsPage.write('By transit', 'Buses 1, 6 and 49. Times at www.buses.example');
  await detailsPage.write('About', ['one', 'two', 'three', 'four', 'five'].join('\n'));
  await detailsPage.write('Good to know', 'b'.repeat(81));
  await expect(detailsPage.counter('Good to know')).toHaveText('1 character over');
  await detailsPage.save();

  await expect(detailsPage.summary).toHaveRole('alert');
  await expect(detailsPage.summary).toContainText('Check 4 things.');
  await expect(detailsPage.problemLinks).toHaveText([
    'Summary is too long',
    'About has too many paragraphs',
    'Good to know is too long',
    'By transit can’t hold a web address',
  ]);
  await expect(detailsPage.field('Summary')).toBeFocused();
  await expect(detailsPage.field('Summary')).toHaveAttribute('aria-invalid', 'true');
  await expect(detailsPage.field('Summary')).toHaveAccessibleDescription(
    /Summary is 29 characters too long\./,
  );
  await expect(detailsPage.field('About')).toHaveAccessibleDescription(
    /About can have up to 4 paragraphs\./,
  );
  await expect(detailsPage.field('Good to know')).toHaveAccessibleDescription(
    /A line of Good to know is 1 character too long\./,
  );
  await expect(detailsPage.field('By transit')).toHaveAccessibleDescription(
    /By transit can’t hold a web address\./,
  );
  await expect(detailsPage.field('Ages')).not.toHaveAttribute('aria-invalid');
  expect(api.detailSaves).toEqual([]);
  await detailsPage.checkAccessibility();

  await detailsPage.showProblem('By transit can’t hold a web address');
  await expect(detailsPage.field('By transit')).toBeFocused();

  // Fixing a field clears its error at once.
  await detailsPage.write('By transit', 'Buses 1, 6 and 49.');
  await expect(detailsPage.summary).toContainText('Check 3 things.');
  await detailsPage.write('Summary', 'Rock pools with a guide.');
  await detailsPage.write('About', 'one\ntwo');
  await detailsPage.write('Good to know', 'Wear wellies.');
  await expect(detailsPage.summary).toHaveCount(0);

  // What only the server can tell comes back against its field.
  api.detailProblems = {
    ages: ['Use plain text on one line.'],
    gettingThere: ['Leave web addresses out.'],
  };
  await detailsPage.save();
  await expect(detailsPage.summary).toContainText('Check 2 things.');
  await expect(detailsPage.problemLinks).toHaveText([
    'Ages: Use plain text on one line',
    'Getting there: Leave web addresses out',
  ]);
  await expect(detailsPage.field('Ages')).toBeFocused();
  await expect(detailsPage.field('Ages')).toHaveAccessibleDescription(
    /Use plain text on one line\./,
  );
  await expect(detailsPage.field('Summary')).toHaveValue('Rock pools with a guide.');
  expect(api.detailSaves).toEqual([]);

  await detailsPage.save();
  await expect(detailsPage.text('Details saved')).toBeVisible();
  await expect(detailsPage.summary).toHaveCount(0);
});

test('keeps what was typed when someone else saved first, until Reload', async ({
  detailsPage,
  api,
}) => {
  stored(api);
  await detailsPage.open();
  await detailsPage.write('On foot', 'Ten minutes along the promenade.');
  api.details.set('seashore', {
    version: 'v2',
    changedBy: 'Tom Okafor',
    changedAt: '2026-06-13T15:00:00Z',
    details: { summary: 'Tom’s newer summary.' },
  });
  await detailsPage.save();
  await expect(detailsPage.problem).toHaveText(
    /Someone else changed these details\.\s*Reload to see theirs\. Nothing typed here is kept\.\s*Reload/,
  );
  await expect(detailsPage.alert).toContainText('Someone else changed these details.');
  await expect(detailsPage.field('On foot')).toHaveValue('Ten minutes along the promenade.');
  await expect(detailsPage.changed).toContainText('Unsaved changes');
  expect(api.detailSaves).toEqual([]);
  await detailsPage.checkAccessibility();

  await detailsPage.reloadDetails();
  await expect(detailsPage.field('Summary')).toHaveValue('Tom’s newer summary.');
  await expect(detailsPage.field('On foot')).toHaveValue('');
  await expect(detailsPage.problem).toHaveCount(0);
  await expect(detailsPage.changed).toHaveText('Last changed by Tom Okafor, 13 June');
  await detailsPage.write('On foot', 'Flat all the way.');
  await detailsPage.save();
  await expect(detailsPage.text('Details saved')).toBeVisible();
});

test('says when a save failed or is not allowed, and keeps what was typed', async ({
  detailsPage,
  api,
}) => {
  stored(api);
  await detailsPage.open();
  await detailsPage.write('On foot', 'Flat all the way.');
  await api.failNext('events/seashore/details');
  await detailsPage.save();
  await expect(detailsPage.problem).toHaveText(
    /Couldn’t save the details\. Please try again\.\s*What you typed is still here\./,
  );
  await expect(detailsPage.field('On foot')).toHaveValue('Flat all the way.');
  await expect(detailsPage.saveButton).toBeEnabled();

  await api.failNext('events/seashore/details', 403);
  await detailsPage.save();
  await expect(detailsPage.problem).toHaveText(
    /You don’t have permission to change these details\.\s*What you typed is still here\./,
  );
  await expect(detailsPage.field('On foot')).toHaveValue('Flat all the way.');
  expect(api.detailSaves).toEqual([]);

  await detailsPage.save();
  await expect(detailsPage.text('Details saved')).toBeVisible();
  await expect(detailsPage.problem).toHaveCount(0);
});

test('asks before unsaved changes are lost', async ({ detailsPage, api }) => {
  stored(api);
  await detailsPage.open();
  await detailsPage.write('On foot', 'Flat all the way.');
  await detailsPage.leave();
  await expect(detailsPage.leaveDialog).toContainText(
    'Your changes to the details of Seashore safari are not saved yet. If you leave, they are lost.',
  );
  await expect(detailsPage.keepButton).toBeFocused();
  await detailsPage.checkAccessibility();
  await detailsPage.keepEditing();
  await detailsPage.expectPath('/events/seashore/details');
  await expect(detailsPage.field('On foot')).toHaveValue('Flat all the way.');

  await detailsPage.leave();
  await detailsPage.leaveWithoutSaving();
  await detailsPage.expectPath('/events');
  expect(api.detailSaves).toEqual([]);
});

test('offers a way on when the details cannot be loaded', async ({ detailsPage, api }) => {
  await api.failNext('events/seashore/details');
  await detailsPage.open();
  await expect(detailsPage.title).toHaveText('Couldn’t load the details');
  await detailsPage.checkAccessibility();
  await detailsPage.retry();
  await expect(detailsPage.title).toHaveText('Seashore safari');

  await detailsPage.open('gone');
  await expect(detailsPage.title).toHaveText('Event unavailable');
  await expect(detailsPage.heading('This event is no longer available')).toBeVisible();
  await detailsPage.returnToEvents();
  await detailsPage.expectPath('/events');
});

for (const appearance of appearances) {
  test(`fits every width with no axe findings in ${appearance.name}`, async ({
    detailsPage,
    api,
  }) => {
    stored(api);
    await detailsPage.view({ width: 320, height: 640 }, appearance);
    await detailsPage.open();
    await expect(detailsPage.title).toHaveText('Seashore safari');
    for (const width of [320, 768, 1280]) {
      await detailsPage.fit(width);
      await detailsPage.checkAccessibility();
    }
    await detailsPage.write('Summary', 'a'.repeat(201));
    await detailsPage.save();
    await expect(detailsPage.summary).toBeVisible();
    await detailsPage.fit(320);
    await detailsPage.checkAccessibility();
  });
}
