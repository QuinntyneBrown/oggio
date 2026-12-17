// Acceptance Test
// Traces to: L2-332, L2-333, L2-335, L2-343
// Description: Someone signs up for a collection's emails on its page and confirms from the link in their inbox.
import type { Page, Route } from '@playwright/test';
import { expect, test as app } from '../fixtures/app';
import { collection, collectionSlug, sections } from '../fixtures/collection';
import { appearances, setView } from '../fixtures/reflow';
import { expectFullTargets } from '../fixtures/targets';
import { CollectionPage } from '../pages/collection';
import { CollectionSignup, ConfirmPage } from '../pages/collection-signup';

const test = app.extend<{ signup: CollectionSignup; confirmation: ConfirmPage }>({
  signup: async ({ api, page }, use) => {
    void api;
    await use(new CollectionSignup(page));
  },
  confirmation: async ({ api, page }, use) => {
    void api;
    await use(new ConfirmPage(page));
  },
});
const withSignup = { ...collection, sections: [...collection.sections, sections.signup] };
const open = async (page: Page, answer: object = withSignup) => {
  const collections = new CollectionPage(page);
  await collections.serve(answer);
  await collections.visit();
  await expect(collections.title).toBeVisible();
  return collections;
};
/** Answers once the test says so. */
function held(status = 202) {
  let answer = () => {};
  const asked = new Promise<void>((resolve) => (answer = resolve));
  return { answer, hold: (route: Route) => asked.then(() => route.fulfill({ status, body: '' })) };
}

test('the box says what is sent, how often and what happens to an address (L2-335 criterion 1)', async ({
  page,
  signup,
}) => {
  await open(page);
  await expect(signup.name).toHaveText('Get updates');
  await expect(signup.words).toHaveText([
    'We’ll email you.',
    'Every Thursday · unsubscribe any time',
  ]);
  await expect(signup.send).toHaveText('Sign up');
  await expect(signup.small).toContainText('We’ll only email you about Summer by the Water.');
  await expect(signup.notice).toHaveAttribute('href', '/privacy');
  await expect(signup.field).toHaveAttribute('autocomplete', 'email');
});

for (const [every, words] of [
  ['monthly', 'Once a month'],
  ['added', 'When new events are added'],
] as const)
  test(`updates that go ${every} say so`, async ({ page, signup }) => {
    await open(page, { ...collection, sections: [{ ...sections.signup, every }] });
    await expect(signup.words.last()).toHaveText(words + ' · unsubscribe any time');
  });

test('"Get updates" leads to the field (L2-332 criterion 4)', async ({ page, signup }) => {
  await open(page);
  await signup.getUpdates.click();
  await expect(signup.field).toBeFocused();
  await expect(signup.field).toBeInViewport();
  await expect(signup.name).toBeInViewport();
});

test('an address that can’t be right is not sent (criterion 2)', async ({ page, signup }) => {
  await signup.serve();
  await open(page);
  for (const email of [
    '',
    'alex',
    'alex@example',
    'alex@@example.com',
    'a'.repeat(243) + '@example.com',
  ]) {
    await signup.signUp(email);
    await expect(signup.problem).toHaveText('That email doesn’t look quite right.');
    await expect(signup.field).toHaveAttribute('aria-invalid', 'true');
    await expect(signup.field).toHaveAccessibleDescription(
      /^That email doesn’t look quite right\./,
    );
    await expect(signup.field).toBeFocused();
  }
  expect(signup.sent).toEqual([]);
});

test('signing up waits once, then says to check the inbox (criterion 3)', async ({
  page,
  signup,
}) => {
  const { answer, hold } = held();
  await signup.serve(hold);
  await open(page);
  await signup.field.fill(' alex@example.com ');
  await signup.field.press('Enter');
  await expect(signup.send).toHaveText('Signing up…');
  await expect(signup.field).not.toBeEditable();
  await signup.send.click({ force: true });
  await signup.field.press('Enter');
  answer();
  await expect(signup.name).toHaveText('Check your inbox');
  await expect(signup.name).toBeFocused();
  await expect(signup.done).toHaveText(
    'We’ve sent a link to alex@example.com. Tap it to confirm and you’ll get Summer by the Water updates — every Thursday.',
  );
  expect(signup.sent).toEqual([{ email: 'alex@example.com' }]);
  // "Get updates" still leads somewhere.
  await signup.getUpdates.click();
  await expect(signup.name).toBeFocused();
});

test('a failure keeps the address to try again (criterion 6)', async ({ page, signup }) => {
  await signup.serve(500);
  await open(page);
  await signup.signUp('alex@example.com');
  await expect(signup.problem).toHaveText('Couldn’t sign you up. Try again.');
  await expect(signup.field).toHaveValue('alex@example.com');
  await expect(signup.field).not.toHaveAttribute('aria-invalid');
  await signup.serve();
  await signup.send.click();
  await expect(signup.name).toHaveText('Check your inbox');
});

test('no answer within 10 seconds is a failure (criterion 6)', async ({ page, signup }) => {
  await page.clock.install();
  await signup.serve(() => undefined);
  await open(page);
  await signup.signUp('alex@example.com');
  await expect(signup.send).toHaveText('Signing up…');
  await page.clock.runFor(9_900);
  await expect(signup.send).toHaveText('Signing up…');
  await page.clock.runFor(200);
  await expect(signup.problem).toHaveText('Couldn’t sign you up. Try again.');
});

test('an address only the server refuses reads as mistyped', async ({ page, signup }) => {
  await signup.serve(400);
  await open(page);
  await signup.signUp('alex@example.com');
  await expect(signup.problem).toHaveText('That email doesn’t look quite right.');
});

test('the box stays when nothing is coming up (L2-333 criterion 5)', async ({ page, signup }) => {
  await open(page, { ...collection, count: 0, sections: [sections.signup] });
  await expect(page.getByRole('heading', { level: 2 })).toHaveText([
    'Nothing’s coming up in Summer by the Water right now.',
    'Get updates',
  ]);
  await expect(signup.getUpdates).toBeVisible();
});

test.describe('the link in the email', () => {
  const waiting = {
    state: 'waiting',
    name: 'Summer by the Water',
    slug: collectionSlug,
    cadence: 'weekly',
  };
  const confirmed = { ...waiting, state: 'confirmed' };

  test('asks first, and confirms once told to (criteria 10 and 11)', async ({
    confirmation,
    page,
  }) => {
    await confirmation.serve(waiting, confirmed);
    await confirmation.open();
    await expect(confirmation.title).toHaveText('Confirm your Summer by the Water updates');
    await expect(confirmation.lead).toHaveText('Not you? Close this page and nothing changes.');
    await expect(page).toHaveTitle('Confirm updates · Oggio');
    expect(confirmation.asked).toEqual(['GET signed.link']);
    await confirmation.confirm.click();
    await expect(confirmation.title).toHaveText('You’re in');
    await expect(confirmation.title).toBeFocused();
    await expect(confirmation.lead).toHaveText(
      'We’ll email you every Thursday with what’s new in Summer by the Water.',
    );
    await expect(confirmation.see).toHaveAttribute('href', '/c/' + collectionSlug);
    expect(confirmation.asked).toEqual(['GET signed.link', 'POST signed.link']);
  });

  test('says the same when it was confirmed before', async ({ confirmation }) => {
    await confirmation.serve(confirmed);
    await confirmation.open();
    await expect(confirmation.title).toHaveText('You’re in');
    await expect(confirmation.confirm).toHaveCount(0);
  });

  test('says when it has ended, and where to sign up again (criterion 12)', async ({
    confirmation,
    page,
  }) => {
    await confirmation.serve({ ...waiting, state: 'expired' });
    await confirmation.open();
    await expect(confirmation.title).toHaveText('This link has expired');
    await expect(confirmation.lead).toHaveText('Sign up again on the Summer by the Water page.');
    await expect(page.getByRole('link', { name: 'Summer by the Water page' })).toHaveAttribute(
      'href',
      '/c/' + collectionSlug,
    );
    await expect(confirmation.confirm).toHaveCount(0);
  });

  test('names nothing when no collection is there', async ({ confirmation }) => {
    await confirmation.serve({ state: 'expired', name: null, slug: null, cadence: null });
    await confirmation.open();
    await expect(confirmation.title).toHaveText('This link has expired');
    await expect(confirmation.lead).toBeEmpty();
    await expect(confirmation.main.getByRole('link')).toHaveCount(0);
  });

  test('can be tried again after a failure', async ({ confirmation }) => {
    await confirmation.serve(waiting, 500);
    await confirmation.open();
    await confirmation.confirm.click();
    await expect(confirmation.alert).toHaveText('Couldn’t confirm. Try again.');
    await expect(confirmation.title).toHaveText('Confirm your Summer by the Water updates');
    await confirmation.serve(waiting, confirmed);
    await confirmation.confirm.click();
    await expect(confirmation.title).toHaveText('You’re in');
  });

  test('still offers to confirm when it could not be read', async ({ confirmation }) => {
    await confirmation.serve(503, confirmed);
    await confirmation.open();
    await expect(confirmation.title).toHaveText('Confirm your updates');
    await expect(confirmation.alert).toHaveText('Couldn’t confirm. Try again.');
    await confirmation.confirm.click();
    await expect(confirmation.title).toHaveText('You’re in');
  });

  test('waits while it confirms', async ({ confirmation }) => {
    const { answer, hold } = held(500);
    await confirmation.serve(waiting, hold);
    await confirmation.open();
    await confirmation.confirm.click();
    await expect(confirmation.confirm).toHaveText('Confirming…');
    await expect(confirmation.confirm).toHaveAttribute('aria-busy', 'true');
    answer();
    await expect(confirmation.confirm).toHaveText('Confirm');
  });
});

// Acceptance Test. Traces to: L2-085 criterion 1, L2-343 criteria 1 to 4
const states = ['form', 'invalid', 'failed', 'sent'] as const;
for (const appearance of appearances)
  for (const width of [320, 1440])
    test(`every state fits and reads well: ${appearance.name} at ${width} px`, async ({
      confirmation,
      page,
      signup,
    }) => {
      await setView(page, { width, height: 900 }, appearance);
      const long = 'a-rather-long-address-for-a-narrow-screen@mail.example.com';
      await signup.serve(500);
      const collections = await open(page);
      for (const state of states) {
        if (state === 'invalid') await signup.signUp('alex');
        if (state === 'failed') await signup.signUp(long);
        if (state === 'sent') {
          await signup.serve();
          await signup.signUp(long);
          await expect(signup.name).toHaveText('Check your inbox');
        } else await expect(signup.problem).toHaveCount(state === 'form' ? 0 : 1);
        await signup.box.scrollIntoViewIfNeeded();
        if (state !== 'sent') await expectFullTargets(signup, state, ['Email', 'Sign up']);
        expect(await collections.sidewaysScroll(), state).toBe(0);
        expect(await signup.accessibilityIssues(), state).toEqual([]);
        // Words in the box's own colour would be invisible, which the checker does not report.
        const ink = await signup.box.evaluate((box) => getComputedStyle(box).color);
        await expect(signup.name).toHaveCSS('color', ink);
      }
      const details = { name: 'Summer by the Water', slug: collectionSlug, cadence: 'weekly' };
      for (const state of ['waiting', 'confirmed', 'expired']) {
        await confirmation.serve({ state, ...details });
        await confirmation.open();
        await expect(confirmation.title).not.toHaveText('Checking your link…');
        expect(await collections.sidewaysScroll(), state).toBe(0);
        expect(await confirmation.accessibilityIssues(), state).toEqual([]);
      }
    });

test('the box is one column on a phone and two from 768 pixels', async ({ page, signup }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await open(page);
  const at = async (part: 'copy' | 'form') =>
    (await signup.box.locator(part === 'copy' ? '.copy' : 'form').boundingBox())!;
  expect((await at('form')).y).toBeGreaterThan((await at('copy')).y + (await at('copy')).height);
  await page.setViewportSize({ width: 768, height: 1024 });
  expect((await at('form')).x).toBeGreaterThan((await at('copy')).x + (await at('copy')).width);
});
