import { expect, type Page } from '@playwright/test';
import type { Screen } from '../pages/screen';

/**
 * Records what each live region would say, in order, as `role: words`. It follows the parts of
 * the ARIA rules that decide whether a message is heard and how often:
 * - a message is read when its region appears or its words change;
 * - nothing is read from a busy region, or from outside an open modal dialog;
 * - an alert inside a status region is read by both;
 * - a log reads only what was added.
 * It is not a screen reader. The walkthrough in docs/test-plans/announcements.md covers those.
 */
export async function recordAnnouncements(page: Page) {
  await page.addInitScript(() => {
    const heard: string[] = [];
    Object.assign(window, { heard });
    const regions = '[role=status], [role=alert], [role=log], [aria-live]:not([aria-live=off])';
    const last = new WeakMap<Element, string>();
    const read = (region: HTMLElement) => {
      const modal = [...document.querySelectorAll('dialog[open]')].at(-1);
      const reachable =
        region.isConnected &&
        region.checkVisibility() &&
        !region.closest('[inert], [aria-hidden=true]') &&
        (!modal || modal.contains(region));
      if (reachable && region.closest('[aria-busy=true]')) return;
      const words = reachable ? region.innerText.replace(/\s+/g, ' ').trim() : '';
      const before = last.get(region) ?? '';
      last.set(region, words);
      if (!words || words === before) return;
      const role = region.role ?? 'live';
      const added = role === 'log' && words.startsWith(before) ? words.slice(before.length) : words;
      heard.push(role + ': ' + added.trim());
    };
    new MutationObserver(() =>
      document.querySelectorAll<HTMLElement>(regions).forEach(read),
    ).observe(document, {
      subtree: true,
      childList: true,
      characterData: true,
      attributes: true,
    });
  });
}

/** Everything heard since the last call. */
export function takeHeard(screen: Screen) {
  return screen.page.evaluate(() => (window as unknown as { heard: string[] }).heard.splice(0));
}

/** Everything heard since the last call must be exactly these messages, once each, in order. */
export async function expectHeard(screen: Screen, messages: (string | RegExp)[]) {
  const heard: string[] = [];
  const take = async () => {
    heard.push(...(await takeHeard(screen)));
    return heard.length;
  };
  await expect.poll(take).toBeGreaterThanOrEqual(messages.length);
  // Leave time for a repeat to arrive.
  await screen.page.evaluate(() => new Promise((done) => setTimeout(done, 150)));
  await take();
  expect(heard).toEqual(
    messages.map((message) =>
      typeof message === 'string' ? message : expect.stringMatching(message),
    ),
  );
}

/** Keep the next matching request waiting until the returned function is called. */
export async function hold(page: Page, url: string, method = 'GET') {
  let release!: () => void;
  const wait = new Promise<void>((done) => (release = done));
  let held = false;
  await page.route(url, async (route) => {
    if (held || route.request().method() !== method) return route.fallback();
    held = true;
    await wait;
    await route.fallback();
  });
  return release;
}
