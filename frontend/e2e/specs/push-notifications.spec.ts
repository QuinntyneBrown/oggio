// Acceptance Test
// Traces to: L2-185, L2-191
// Description: The notifications switch follows this browser's own permission and subscription, asks only when turned on and saves what it did.
import type { Page } from '@playwright/test';
import { maya, signedIn } from '../fixtures/account';
import { expect, test } from '../fixtures/app';

test.use({ complete: true });

interface Browser {
  permission?: NotificationPermission;
  /** What the visitor answers the prompt with; 'wait' leaves it open. */
  answer?: NotificationPermission | 'wait';
  subscribed?: boolean;
  supported?: boolean;
}

const endpoint = 'https://fcm.googleapis.com/fcm/send/fictional';

/** Stands in for the browser's Notification, service worker and Push objects. */
async function browser(page: Page, options: Browser = {}) {
  await page.addInitScript(
    ({
      permission = 'default',
      answer = 'granted',
      subscribed = false,
      supported = true,
      endpoint,
    }) => {
      const log: string[] = [];
      Object.assign(window, { pushLog: log });
      if (!supported) {
        delete (window as { PushManager?: unknown }).PushManager;
        return;
      }
      let state = permission;
      let held = subscribed;
      Object.defineProperty(window, 'Notification', {
        value: {
          get permission() {
            return state;
          },
          requestPermission: () => {
            log.push('asked');
            if (answer === 'wait') return new Promise(() => {});
            state = answer;
            return Promise.resolve(answer);
          },
        },
      });
      const subscription = () => ({
        endpoint,
        toJSON: () => ({ endpoint, keys: { p256dh: 'P'.repeat(87), auth: 'A'.repeat(22) } }),
        unsubscribe: async () => {
          held = false;
          log.push('unsubscribed');
          return true;
        },
      });
      const registration = {
        pushManager: {
          getSubscription: async () => (held ? subscription() : null),
          subscribe: async () => {
            held = true;
            log.push('subscribed');
            return subscription();
          },
        },
      };
      Object.defineProperty(navigator, 'serviceWorker', {
        value: {
          register: async (url: string) => {
            log.push('registered ' + url);
            return registration;
          },
          ready: Promise.resolve(registration),
          getRegistration: async () => registration,
        },
      });
    },
    { ...options, endpoint },
  );
}

async function server(page: Page, failing = false) {
  const calls: { method: string; body: unknown }[] = [];
  await page.route('**/api/account/delivery', (route) =>
    route.fulfill({ json: { email: false, pushKey: 'B'.repeat(87) } }),
  );
  await page.route('**/api/account/push-subscription', (route) => {
    calls.push({ method: route.request().method(), body: route.request().postDataJSON() });
    return route.fulfill({ status: failing ? 500 : 204 });
  });
  return calls;
}

const toggle = (page: Page) => page.getByRole('switch', { name: 'Notifications on this device' });
const log = (page: Page) =>
  page.evaluate(() => (window as unknown as { pushLog: string[] }).pushLog);
const ready = 'A nudge when today’s pick is ready, or changes';

test.beforeEach(async ({ account, page }) => {
  await signedIn(page, account && maya);
});

test('turning it on asks, subscribes and saves this browser; turning it off removes it', async ({
  page,
}) => {
  await browser(page);
  const calls = await server(page);
  await page.goto('/account');
  await expect(toggle(page)).not.toBeChecked();
  await expect(toggle(page)).toHaveAccessibleDescription('Your browser will ask first');
  // Nothing is asked or registered by opening the page.
  expect(await log(page)).toEqual([]);
  await toggle(page).check();
  await expect(toggle(page)).toHaveAccessibleDescription(ready);
  await expect(page.getByRole('status').filter({ hasText: 'Saved.' })).toBeVisible();
  expect(await log(page)).toEqual(['asked', 'registered /push-worker.js', 'subscribed']);
  expect(calls).toEqual([
    { method: 'PUT', body: { endpoint, keys: { p256dh: 'P'.repeat(87), auth: 'A'.repeat(22) } } },
  ]);
  await toggle(page).uncheck();
  // The switch reads off at once; the browser and server follow.
  await expect.poll(async () => (await log(page)).at(-1)).toBe('unsubscribed');
  await expect(toggle(page)).toBeEnabled();
  await expect(toggle(page)).not.toBeChecked();
  // Permission was given, so the browser will not ask again.
  await expect(toggle(page)).toHaveAccessibleDescription(ready);
  expect(calls[1]).toEqual({ method: 'DELETE', body: { endpoint } });
});

test('while the browser asks, the switch waits', async ({ page }) => {
  await browser(page, { answer: 'wait' });
  await server(page);
  await page.goto('/account');
  await toggle(page).click();
  await expect(toggle(page)).toBeDisabled();
  await expect(toggle(page)).toHaveAttribute('aria-busy', 'true');
  await expect(toggle(page)).toHaveAccessibleDescription('Waiting for your browser…');
});

test('a dismissed prompt returns to off and says nothing', async ({ page }) => {
  await browser(page, { answer: 'default' });
  const calls = await server(page);
  await page.goto('/account');
  await toggle(page).click();
  await expect(toggle(page)).toBeEnabled();
  await expect(toggle(page)).not.toBeChecked();
  await expect(toggle(page)).toHaveAccessibleDescription('Your browser will ask first');
  await expect(page.getByRole('status').filter({ hasText: /\S/ })).toHaveCount(0);
  expect(calls).toEqual([]);
});

test('a refusal blocks the switch and says so once', async ({ page }) => {
  await browser(page, { answer: 'denied' });
  await server(page);
  await page.goto('/account');
  await toggle(page).click();
  await expect(toggle(page)).toBeDisabled();
  await expect(toggle(page)).toHaveAccessibleDescription(
    'Blocked in this browser. Allow notifications for Oggio in your browser’s site settings.',
  );
  await expect(page.getByText('Notifications are blocked for Oggio in this browser.')).toHaveCount(
    1,
  );
});

test('an earlier refusal shows blocked without asking or a message', async ({ page }) => {
  await browser(page, { permission: 'denied' });
  await server(page);
  await page.goto('/account');
  await expect(toggle(page)).toBeDisabled();
  await expect(toggle(page)).toHaveAccessibleDescription(/^Blocked in this browser\./);
  await expect(page.getByText('Notifications are blocked for Oggio')).toHaveCount(0);
  expect(await log(page)).toEqual([]);
});

test('a browser without push says so', async ({ account, page }) => {
  await browser(page, { supported: false });
  await server(page);
  await page.goto('/account');
  await expect(toggle(page)).toBeDisabled();
  await expect(toggle(page)).toHaveAccessibleDescription('This browser can’t show notifications.');
  expect(await account.accessibilityIssues()).toEqual([]);
});

for (const [permission, subscribed, on] of [
  ['granted', true, true],
  ['granted', false, false],
  ['default', true, false],
] as const) {
  test(`with permission ${permission} and ${subscribed ? 'a' : 'no'} subscription it shows ${on ? 'on' : 'off'}`, async ({
    page,
  }) => {
    await browser(page, { permission, subscribed });
    await server(page);
    await page.goto('/account');
    await expect(toggle(page)).toBeEnabled();
    await expect(toggle(page)).toBeChecked({ checked: on });
  });
}

test('signing out leaves this browser with no subscription', async ({ account, page }) => {
  await browser(page, { permission: 'granted', subscribed: true });
  await server(page);
  await page.route('**/api/auth/sign-out', (route) => route.fulfill({ status: 204 }));
  await page.goto('/account');
  await expect(toggle(page)).toBeChecked();
  await account.signOut.click();
  await expect(page).toHaveURL('/');
  await expect.poll(async () => (await log(page)).includes('unsubscribed')).toBe(true);
});

test('the worker always shows one notification and opens Today, and caches nothing', async ({
  page,
}) => {
  await page.goto('/account');
  const source = await (await page.request.get('/push-worker.js')).text();
  const result = await page.evaluate(async (code) => {
    const handlers: Record<string, (event: unknown) => void> = {};
    const shown: unknown[] = [];
    const opened: string[] = [];
    const self = {
      addEventListener: (name: string, handler: (event: unknown) => void) =>
        (handlers[name] = handler),
      registration: {
        showNotification: async (title: string, options: unknown) => shown.push({ title, options }),
      },
      clients: { matchAll: async () => [], openWindow: async (url: string) => opened.push(url) },
    };
    new Function('self', code)(self);
    const waits: Promise<unknown>[] = [];
    const waitUntil = (work: Promise<unknown>) => waits.push(work);
    handlers['push']({
      data: { json: () => ({ title: 'Today’s pick changed', body: 'Family swim · 2:00 PM' }) },
      waitUntil,
    });
    handlers['push']({ data: null, waitUntil });
    handlers['notificationclick']({ notification: { close() {} }, waitUntil });
    await Promise.all(waits);
    return { events: Object.keys(handlers), shown, opened };
  }, source);
  expect(result.events).toEqual(['push', 'notificationclick']);
  expect(result.shown).toEqual([
    {
      title: 'Today’s pick changed',
      options: { body: 'Family swim · 2:00 PM', icon: '/apple-touch-icon.png', tag: 'oggio-today' },
    },
    { title: 'Oggio', options: { body: '', icon: '/apple-touch-icon.png', tag: 'oggio-today' } },
  ]);
  expect(result.opened).toEqual(['/']);
});
