// Acceptance Test
// Traces to: L2-297, L2-302
// Description: Share an event from its page: copy the link, or hand it to WhatsApp, email or the device.
import { expect, test as app } from '../fixtures/app';
import { eventSlug, fullEvent, photo } from '../fixtures/event';
import { EventPage } from '../pages/event';

const test = app.extend<{ event: EventPage }>({
  event: async ({ api, page }, use) => {
    void api;
    await use(new EventPage(page));
  },
});
const address = 'https://oggio.ca/e/' + eventSlug;
const text = 'Animal tales storytime · Sat 18 July, 11:00 AM';

test('opens as a dialog, shows the preview and the link, and returns focus (L2-297 criteria 1 to 3)', async ({
  event,
  page,
}) => {
  await event.serve(fullEvent);
  await event.visit();
  await event.barShare.click();
  await expect(event.sheet).toBeVisible();
  expect(await event.focusName()).not.toBe('outside the dialog');
  // A bottom sheet below MD.
  const panel = event.sheet.locator('.dialog__panel');
  await expect
    .poll(async () => {
      const sheet = (await panel.boundingBox())!;
      return Math.round(sheet.y + sheet.height);
    })
    .toBe(page.viewportSize()!.height);
  const preview = event.sheet.locator('.share-sheet__preview');
  await expect(preview.locator('img')).toHaveAttribute('src', photo);
  await expect(preview.locator('img')).toHaveAttribute('alt', '');
  await expect(preview.locator('p')).toHaveText([
    'oggio.ca',
    'Animal tales storytime',
    'Sat 18 July · Rockcliffe Park branch · Free',
  ]);
  await expect(event.linkField).toHaveValue('oggio.ca/e/' + eventSlug);
  await expect(event.linkField).toHaveAttribute('readonly', '');
  await expect(event.linkField).toHaveAccessibleDescription(
    'Anyone with the link can see this page. They don’t need an account.',
  );
  // The link selects itself on focus.
  await event.linkField.focus();
  expect(
    await event.linkField.evaluate((field: HTMLInputElement) => [
      field.selectionStart,
      field.selectionEnd === field.value.length,
    ]),
  ).toEqual([0, true]);
  await expect(event.way('WhatsApp (opens in a new tab)')).toHaveAttribute(
    'href',
    'https://wa.me/?text=' + encodeURIComponent(text + '\n' + address),
  );
  await expect(event.way('WhatsApp')).toHaveAttribute('target', '_blank');
  await expect(event.way('WhatsApp')).toHaveAttribute('rel', 'noopener noreferrer');
  await expect(event.way('Email')).toHaveAttribute(
    'href',
    'mailto:?subject=' +
      encodeURIComponent('Animal tales storytime') +
      '&body=' +
      encodeURIComponent(text + '\n' + address),
  );
  // This browser has no share menu of its own, so "More" is left out.
  await expect(event.sheet.getByRole('button', { name: 'More' })).toHaveCount(0);
  await page.keyboard.press('Escape');
  await expect(event.sheet).toBeHidden();
  await expect(event.barShare).toBeFocused();
  await event.barShare.click();
  await event.sheet.getByRole('button', { name: 'Close' }).click();
  await expect(event.sheet).toBeHidden();
  await expect(event.barShare).toBeFocused();
});

test('is centred from MD and shows no photo for an event without one', async ({ event, page }) => {
  await page.setViewportSize({ width: 1024, height: 800 });
  await event.serve({ ...fullEvent, photos: undefined, price: 6 });
  await event.visit();
  await event.share.click();
  const panel = (await event.sheet.locator('.dialog__panel').boundingBox())!;
  expect(panel.y + panel.height).toBeLessThan(790);
  expect(Math.abs(panel.x + panel.width / 2 - 512)).toBeLessThan(2);
  await expect(event.sheet.locator('.share-sheet__preview img')).toHaveCount(0);
  await expect(event.sheet.locator('.share-sheet__line')).toHaveText(
    'Sat 18 July · Rockcliffe Park branch · From $6',
  );
});

test('copies the full address, says so once and closes (L2-297 criterion 4)', async ({
  event,
  page,
  context,
}) => {
  await context.grantPermissions(['clipboard-read', 'clipboard-write']);
  await event.serve(fullEvent);
  await event.visit();
  await event.barShare.click();
  await event.copy.click();
  await expect(event.sheet).toBeHidden();
  expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(address);
  await expect(event.message).toHaveText('Link copied');
  await expect(event.message).toHaveAttribute('role', 'status');
  await expect(event.message).toHaveCount(1);
  await expect(event.barShare).toBeFocused();
});

test('keeps the sheet open and selects the link when the clipboard is blocked (L2-297 criterion 5)', async ({
  event,
  page,
}) => {
  await page.addInitScript(() =>
    Object.defineProperty(navigator, 'clipboard', {
      value: { writeText: () => Promise.reject(new DOMException('Blocked', 'NotAllowedError')) },
    }),
  );
  await event.serve(fullEvent);
  await event.visit();
  await event.barShare.click();
  await event.copy.click();
  await expect(event.sheet.getByRole('alert')).toHaveText('Press Ctrl+C or ⌘C to copy');
  await expect(event.sheet).toBeVisible();
  await expect(event.copy).toHaveText('Copy');
  await expect(event.linkField).toBeFocused();
  await expect(event.linkField).toHaveAccessibleDescription(
    'Anyone with the link can see this page. They don’t need an account. Press Ctrl+C or ⌘C to copy',
  );
  expect(
    await event.linkField.evaluate(
      (field: HTMLInputElement) => field.selectionEnd! - field.selectionStart!,
    ),
  ).toBe(('oggio.ca/e/' + eventSlug).length);
  await expect(event.message).toHaveCount(0);
  expect(await event.accessibilityIssues()).toEqual([]);
});

test('hands the event to the device’s own share menu from "More" (L2-297 criterion 8)', async ({
  event,
  page,
}) => {
  await page.addInitScript(() => {
    const state = window as unknown as { shared: unknown[] };
    state.shared = [];
    Object.defineProperty(navigator, 'share', {
      value: (data: unknown) => {
        state.shared.push(data);
        return Promise.resolve();
      },
    });
  });
  await event.serve(fullEvent);
  await event.visit();
  await event.barShare.click();
  await event.sheet.getByRole('button', { name: 'More' }).click();
  expect(await page.evaluate(() => (window as unknown as { shared: unknown[] }).shared)).toEqual([
    { title: 'Animal tales storytime', text, url: address },
  ]);
});
