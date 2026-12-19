// Acceptance Test
// Traces to: L2-285, L2-286, L2-287, L2-288, L2-290, L2-291, L2-292
// Description: From Today or a film, a signed-in family picks people, adds a note and shares, and hears what happened.
import { test as base, expect } from '../fixtures/app';
import { signedIn } from '../fixtures/account';
import { day } from '../fixtures/day';
import { film, shareApi, story, storyId } from '../fixtures/share';
import { SharePage } from '../pages/share';

const test = base.extend<{
  available: boolean;
  share: SharePage;
  api2: Awaited<ReturnType<typeof shareApi>>;
}>({
  complete: true,
  available: true,
  api2: async ({ api, page, available }, use) => {
    void api;
    await signedIn(page);
    await use(await shareApi(page, { available }));
  },
  share: async ({ page, api2 }, use) => {
    void api2;
    await use(new SharePage(page));
  },
});
const pick = { ...day.picks[0], id: storyId, title: story.title };

test.describe('the way in', () => {
  test('a pick opens Share, and Back returns to the same button', async ({
    page,
    share,
    today,
  }) => {
    await page.route('**/api/today', (route) =>
      route.fulfill({ json: { ...day, picks: [{ ...pick, id: 'cd34'.repeat(16) }, pick] } }),
    );
    await today.open();
    // Share is an item in the ⋯ menu of a pick strip.
    await page
      .getByRole('button', { name: 'More for ' + story.title })
      .last()
      .click();
    const link = page.getByRole('menuitem', { name: 'Share ' + story.title }).last();
    await link.press('Enter');
    await expect(page).toHaveURL('/share/event/' + storyId);
    await expect(share.title).toHaveText('Share this');
    await expect(share.title).toBeFocused();
    await expect(page).toHaveTitle('Share · Oggio');
    await share.link('Back').press('Enter');
    await expect(page).toHaveURL('/today');
    await expect(link).toBeFocused();
    await expect(link).toBeInViewport();
  });

  test('a film opens Share by its number', async ({ page, share, api2, today }) => {
    api2.event = film;
    const release = {
      ...{ id: 24, title: film.title, release: '2026-07-11', certificate: 'PG', runtime: 94 },
      poster: '/images/charlie-brown-christmas.jpg',
    };
    await page.route('**/api/today', (route) =>
      route.fulfill({ json: { ...day, films: [release], filmSearch: true } }),
    );
    await today.open();
    await page.getByRole('link', { name: /^(?!Event details).*The Lighthouse Fox/ }).click();
    await page.getByRole('link', { name: 'Share ' + film.title }).click();
    await expect(page).toHaveURL('/share/film/24');
    await share.person('Luca').check();
    await share.send.click();
    await expect(
      share.text(
        'They’ll get an email about The Lighthouse Fox in the next minute, with a link to oggio.ca.',
      ),
    ).toBeVisible();
    await share.link('Back to the film').click();
    await expect(page).toHaveURL('/today/films/24');
  });

  test('a browser that is not signed in goes to sign in, with the way back', async ({
    page,
    api,
  }) => {
    void api;
    await shareApi(page);
    await page.goto('/share/event/' + storyId);
    await expect(page).toHaveURL(
      '/sign-in?return=' + encodeURIComponent('/share/event/' + storyId),
    );
  });

  test('an address that names no event opens Today', async ({ page, share }) => {
    await share.open('event', 'not-an-id');
    await expect(page).toHaveURL('/today');
  });

  test.describe('while sharing is off', () => {
    test.use({ available: false });
    test('nothing offers it and a share address opens Today', async ({
      page,
      share,
      api2,
      today,
    }) => {
      await page.route('**/api/today', (route) =>
        route.fulfill({ json: { ...day, picks: [pick] } }),
      );
      await share.open();
      await expect(page).toHaveURL('/today');
      await expect(today.heading(story.title)).toBeVisible();
      await expect(page.getByRole('link', { name: /^Share/ })).toHaveCount(0);
      expect(api2.asked).toBe(1);
    });
  });
});

test('it opens with the event, everyone at home but nobody chosen', async ({ page, share }) => {
  await share.open();
  await expect(share.main.getByText(story.title).first()).toBeVisible();
  await expect(share.main.getByText(`${story.when} · ${story.where}`).first()).toBeVisible();
  await expect(share.row('Luca')).toContainText('Luca · Partner');
  await expect(share.row('Luca')).toContainText('luca@example.test');
  await expect(share.row('Leo')).toContainText('Leo · 8');
  await expect(share.row('Leo')).toContainText('No email yet');
  await expect(share.person('Leo')).toBeDisabled();
  expect(
    await page
      .getByRole('checkbox')
      .evaluateAll((all) => all.map((x) => (x as HTMLInputElement).labels![0].textContent!.trim())),
  ).toEqual(['Luca', 'Leo', 'Ada', 'Nonna Rosa', 'Priya'].map((x) => 'Share with ' + x));
  await expect(page.getByRole('checkbox', { checked: true })).toHaveCount(0);
  await expect(share.send).toHaveText('Pick someone to share with');
  await expect(share.send).toBeDisabled();
});

test('a family with nobody else at home sees only other people', async ({ share, api2 }) => {
  api2.family = [];
  await share.open();
  await expect(share.heading('Other people')).toBeVisible();
  await expect(share.heading('Your family')).toHaveCount(0);
});

test('a family email is checked, saved, changed and removed', async ({ share, api2 }) => {
  await share.open();
  await share.button('Add email for Leo').press('Enter');
  const email = share.page.getByLabel('Leo’s email');
  await expect(email).toBeFocused();
  await expect(share.button('Save')).toBeDisabled();
  for (const [value, problem] of [
    ['leo@example', 'Check the email address'],
    ['leo@refused.test', 'Check the email address'],
    [' LUCA@example.test', 'Luca already has this email'],
  ]) {
    await email.fill(value);
    await email.press('Enter');
    await expect(share.alert).toHaveText([problem]);
    // The browser itself trims an email field.
    await expect(email).toHaveValue(value.trim());
  }
  expect(api2.family[1].email).toBeNull();
  await email.fill(' leo@example.test ');
  await share.button('Save').click();
  await expect(share.person('Leo')).toBeChecked();
  await expect(share.button('Change email for Leo')).toBeFocused();
  expect(api2.family[1].email).toBe('leo@example.test');
  await expect(share.send).toHaveText('Share with 1 person');

  await share.button('Change email for Leo').click();
  await expect(email).toHaveValue('leo@example.test');
  await share.button('Cancel').click();
  await expect(share.button('Change email for Leo')).toBeFocused();
  await share.button('Change email for Leo').click();
  await email.fill('');
  await share.button('Save').click();
  await expect(share.row('Leo')).toContainText('No email yet');
  await expect(share.person('Leo')).not.toBeChecked();
  await expect(share.person('Leo')).toBeDisabled();
});

test('other people are saved, or used once', async ({ share, api2 }) => {
  await share.open();
  await share.button('Add someone').press('Enter');
  await expect(share.name).toBeFocused();
  await expect(share.page.getByLabel('Save for next time')).toBeChecked();
  await share.button('Add').click();
  await expect(share.alert).toHaveText([
    'Add a name so you know who it is.',
    'Check the email address',
  ]);
  for (const [name, problem] of [
    ['x'.repeat(61), 'Use 60 characters or fewer.'],
    ['win.example.test', 'Enter just a name.'],
  ]) {
    await share.name.fill(name);
    await share.email.fill('jo@example.test');
    await share.button('Add').click();
    await expect(share.alert).toHaveText([problem]);
  }
  await share.name.fill('Jo');
  await share.email.fill('Rosa@example.test');
  await share.button('Add').click();
  await expect(share.alert).toHaveText('Nonna Rosa already has this email');
  await share.button('Cancel').click();
  await expect(share.button('Add someone')).toBeFocused();

  await share.add('Uncle Ben', 'ben@example.test');
  await expect(share.person('Uncle Ben')).toBeChecked();
  expect(api2.people.map((x) => x.name)).toContain('Uncle Ben');
  await share.add('Auntie Jo', 'jo@example.test', false);
  await expect(share.person('Auntie Jo')).toBeChecked();
  await expect(share.row('Auntie Jo')).toContainText('jo@example.test · Just this once');
  await expect(share.status.filter({ hasText: 'Auntie Jo added' })).toHaveCount(1);
  expect(api2.people.map((x) => x.name)).not.toContain('Auntie Jo');
});

test('a full list still takes someone just for this share', async ({ share, api2 }) => {
  api2.people = Array.from({ length: 50 }, (_, i) => ({
    ...{ id: 'p' + i, name: 'Person ' + i, email: `p${i}@example.test`, stopped: false },
  }));
  await share.open();
  await share.add('Jo', 'jo@example.test');
  await expect(share.alert).toHaveText('You’ve saved 50 people. Remove one to add another.');
  await share.page.getByLabel('Save for next time').uncheck();
  await share.button('Add').click();
  await expect(share.person('Jo')).toBeChecked();
});

test('a saved person can be changed, removed and put back', async ({ share, api2 }) => {
  await share.open();
  await share.button('Edit Priya').click();
  await share.name.fill('Priya S');
  await share.button('Save').click();
  await expect(share.button('Edit Priya S')).toBeFocused();
  expect(api2.people[1]).toMatchObject({ name: 'Priya S', email: 'priya@example.test' });
  await share.person('Priya S').check();
  await share.button('Edit Priya S').click();
  await share.button('Remove Priya S').click();
  await expect(share.person('Priya S')).toHaveCount(0);
  await expect(share.button('Add someone')).toBeFocused();
  expect(api2.people.map((x) => x.name)).toEqual(['Nonna Rosa']);
  await share.button('Undo').click();
  await expect(share.person('Priya S')).toBeChecked();
  expect(api2.people.map((x) => x.name)).toEqual(['Nonna Rosa', 'Priya S']);
});

test('a share names who gets it and is sent once', async ({ page, share, api2 }) => {
  await share.open();
  await share.person('Luca').check();
  await share.person('Nonna Rosa').check();
  await share.add('Auntie Jo', 'jo@example.test', false);
  await expect(share.text('To Luca, Nonna Rosa and Auntie Jo')).toBeVisible();
  await share.note.fill('Fancy it?');
  let finish = () => {};
  api2.wait = new Promise<void>((done) => (finish = done));
  await share.send.press('Enter');
  await expect(share.send).toHaveText('Sending…');
  await expect(share.send).toBeFocused();
  await share.send.press('Enter');
  finish();
  await expect(share.title).toHaveText('Shared with Luca, Nonna Rosa and Auntie Jo');
  await expect(share.title).toBeFocused();
  await expect(
    share.text(
      'They’ll get an email about Animal tales storytime in the next minute, with a link to the event and to oggio.ca.',
    ),
  ).toBeVisible();
  expect(api2.sends).toHaveLength(1);
  expect(api2.sends[0].key).toMatch(/^[\da-f-]{36}$/);
  // The event is named, never described.
  expect(api2.sends[0].body).toEqual({
    kind: 'event',
    id: storyId,
    contacts: ['partner-id', 'rosa-id'],
    people: [{ name: 'Auntie Jo', email: 'jo@example.test' }],
    note: 'Fancy it?',
  });
  expect(await share.accessibilityIssues()).toEqual([]);
  await share.button('Share with someone else').click();
  await expect(share.title).toBeFocused();
  await expect(page.getByRole('checkbox', { checked: true })).toHaveCount(0);
  await expect(share.note).toHaveValue('Fancy it?');
  await share.person('Priya').check();
  await share.send.click();
  await expect(share.link('Back to today')).toHaveAttribute('href', '/today');
  expect(api2.sends[1].key).not.toBe(api2.sends[0].key);
});

test('a failure keeps everything, and trying again repeats the same request', async ({
  share,
  api2,
}) => {
  await share.open();
  await share.person('Luca').check();
  await share.note.fill('Fancy it?');
  api2.answer = { status: 503 };
  await share.send.click();
  await expect(share.alert).toContainText('Couldn’t share this. Please try again.');
  await expect(share.alert).toContainText('Your choices and your note are still here.');
  await expect(share.person('Luca')).toBeChecked();
  await expect(share.note).toHaveValue('Fancy it?');
  await share.send.click();
  await expect.poll(() => api2.sends.length).toBe(2);
  await expect(share.send).toHaveText('Share with 1 person');
  // A different share is a different request.
  await share.note.fill('Fancy it, then?');
  api2.answer = undefined;
  await share.send.click();
  await expect(share.title).toHaveText('Shared with Luca');
  const [first, again, changed] = api2.sends.map((x) => x.key);
  expect(again).toBe(first);
  expect(changed).not.toBe(first);
});

test('a note takes no links', async ({ share, api2 }) => {
  await share.open();
  await share.person('Luca').check();
  await expect(share.note).toHaveAttribute('maxlength', '500');
  await share.note.fill('Tickets at www.example.com');
  await share.send.click();
  await expect(share.alert).toHaveText(
    'Leave links out of your note. The event’s link is already in the email.',
  );
  await expect(share.note).toBeFocused();
  expect(api2.sends).toEqual([]);
  await share.note.fill('Tickets at the door');
  await expect(share.alert).toHaveCount(0);
  await share.send.click();
  await expect(share.title).toHaveText('Shared with Luca');
});

test('the daily limit says when to try again', async ({ share, api2 }) => {
  api2.answer = {
    status: 429,
    json: { detail: 'You’ve shared a lot today. Try again tomorrow.' },
  };
  await share.open();
  await share.person('Luca').check();
  await share.send.click();
  await expect(share.alert).toContainText('You’ve shared a lot today.');
  await expect(share.alert).toContainText('Try again tomorrow.');
});

test('someone who stopped these emails cannot be picked', async ({ share, api2 }) => {
  api2.people[1].stopped = true;
  await share.open();
  await expect(share.row('Priya')).toContainText('Doesn’t want these emails');
  await expect(share.person('Priya')).toBeDisabled();

  // Someone may stop them while the page is open, and an address used once is only checked now.
  await share.person('Nonna Rosa').check();
  await share.add('Jo', 'jo@example.test', false);
  api2.people[0].stopped = true;
  api2.answer = {
    status: 409,
    json: {
      detail: 'Nonna Rosa and Jo don’t want these emails',
      stopped: ['rosa@example.test', 'jo@example.test'],
    },
  };
  await share.send.click();
  await expect(share.alert).toContainText('Nonna Rosa and Jo don’t want these emails');
  for (const name of ['Nonna Rosa', 'Jo']) {
    await expect(share.row(name)).toContainText('Doesn’t want these emails');
    await expect(share.person(name)).toBeDisabled();
    await expect(share.person(name)).not.toBeChecked();
  }
  await expect(share.send).toBeDisabled();
});

for (const detail of ['This event is over.', 'This event is no longer listed.']) {
  test(`${detail} is said when it opens or is sent`, async ({ share, api2 }) => {
    await share.open();
    await share.person('Luca').check();
    api2.answer = { status: 410, json: { detail } };
    await share.send.click();
    await expect(share.title).toHaveText(detail);
    await expect(share.title).toBeFocused();
    await expect(share.text('Today has what’s still on.')).toBeVisible();
    await expect(share.link('Back to today')).toBeVisible();
    api2.event = { status: 410, detail };
    await share.open();
    await expect(share.title).toHaveText(detail);
    expect(await share.accessibilityIssues()).toEqual([]);
  });
}

test('the preview follows the note from LG and is left out below it', async ({
  page,
  share,
  api2,
}) => {
  await page.setViewportSize({ width: 1280, height: 900 });
  await share.open();
  await expect(share.preview).toContainText('Maya via Oggio · hello@oggio.ca');
  await expect(share.preview).toContainText('Maya shared: Animal tales storytime');
  await expect(share.preview).toContainText('Maya thought you’d like this');
  await expect(share.preview).toContainText('See the event');
  await share.note.fill('See you there?');
  await expect(share.preview).toContainText('“See you there?”');
  // It only shows the email, so the keyboard passes it by.
  await expect(share.preview.locator('a, button, [tabindex]')).toHaveCount(0);
  await page.setViewportSize({ width: 991, height: 900 });
  await expect(share.preview).toBeHidden();
  await page.setViewportSize({ width: 1280, height: 900 });
  api2.event = film;
  await share.open('film', '24');
  await expect(share.preview).toContainText(film.title);
  await expect(share.preview).not.toContainText('See the event');
});

for (const theme of ['light', 'dark'] as const)
  test(`it fits every width in the ${theme} theme`, async ({ page, share, api2 }) => {
    api2.family[0].name = 'Bartholomew-Alexandre';
    api2.family[0].email =
      'bartholomew.alexandre.vanderberg-desrosiers@correspondence.example.test';
    api2.event = { ...story, title: 'Saturday drop-in: build, paint and tell stories'.repeat(3) };
    await share.useDeviceTheme(theme);
    for (const width of [320, 390, 640, 768, 992, 1280]) {
      await page.setViewportSize({ width, height: 700 });
      await share.open();
      await share.person('Bartholomew-Alexandre').check();
      await share.button('Add someone').click();
      await share.button('Add').click();
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      expect(await share.accessibilityIssues()).toEqual([]);
      expect(await share.unlabelledFields()).toEqual([]);
      expect(await share.brokenDescriptions()).toEqual([]);
    }
  });

test('the title, the rows and the preview keep the design’s places', async ({ page, share }) => {
  await share.open();
  const person = share.person('Luca');
  const action = page.getByRole('button', { name: 'Change email for Luca' });
  const list = page.getByRole('region', { name: 'Your family' }).getByRole('list');
  for (const width of [390, 768, 1280]) {
    await page.setViewportSize({ width, height: 900 });
    await expect(share.title).toHaveCSS('font-size', width < 768 ? '30px' : '40px');
    const [tick, change, edge] = [
      (await person.boundingBox())!,
      (await action.boundingBox())!,
      (await list.boundingBox())!,
    ];
    // The button is beside the name, not under it, and both ends meet the edge of the list.
    expect(tick.width).toBe(24);
    expect(Math.abs(tick.x - edge.x)).toBeLessThanOrEqual(1);
    expect(Math.abs(change.y + change.height / 2 - (tick.y + tick.height / 2))).toBeLessThanOrEqual(
      2,
    );
    expect(Math.abs(change.x + change.width - 12 - (edge.x + edge.width))).toBeLessThanOrEqual(1);
  }
});
test('on a phone the button stays in reach and never covers the focused field', async ({
  page,
  share,
}) => {
  await page.setViewportSize({ width: 390, height: 640 });
  await share.open();
  await share.person('Luca').check();
  await expect(share.send).toBeInViewport({ ratio: 1 });
  expect((await share.send.boundingBox())!.width).toBeGreaterThan(340);
  /** The focused control when something else is drawn over its bottom edge, or over all of it. */
  const covered = (whole = false) =>
    page.evaluate((whole) => {
      const field = document.activeElement!;
      const box = field.getBoundingClientRect();
      const seen = (y: number) => {
        const hit = document.elementFromPoint(box.x + box.width / 2, y);
        return !!hit && (field.contains(hit) || !!hit.closest('label')?.contains(field));
      };
      return seen(box.bottom - 2) || (whole && seen(box.top + 2))
        ? null
        : field.id || field.textContent;
    }, whole);
  const walk = async (whole?: boolean) => {
    await share.title.evaluate((x) => x.focus());
    for (let i = 0; i < 12; i++) {
      await page.keyboard.press('Tab');
      expect(await covered(whole)).toBeNull();
    }
  };
  await walk();
  // The offer to undo sits above the button, not over it.
  await share.button('Edit Priya').click();
  await share.button('Remove Priya').click();
  await expect(share.button('Undo')).toBeVisible();
  await page.evaluate(() => scrollTo(0, 0));
  const send = (await share.send.boundingBox())!;
  // The message slides into place.
  await expect(async () => {
    const undo = (await share.button('Undo').boundingBox())!;
    expect(undo.y + undo.height).toBeLessThan(send.y);
  }).toPass({ timeout: 5000 });
  await walk(true);
});
