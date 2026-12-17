// Acceptance Test
// Traces to: L2-189, L2-190, L2-214, L2-289, L2-336
// Description: Each email the server builds looks like its mock at every width and in both themes, and keeps its look in a mail app that leaves out style sheets or pictures.
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/pages';
import { fonts, mocks, shipped } from '../fixtures/visual';
import { accessibilityIssues } from '../pages/screen';

// EmailLookTests.cs holds these files to what the server sends.
const built = (name: string) =>
  readFileSync(resolve('e2e/references/emails', name + '.html'), 'utf8');
const emails = [
  'morning-email/default',
  'morning-email/one',
  'morning-email/likely',
  'sunday-email/default',
  'export-email/default',
  'share-email/default',
  'share-email/plain',
  'share-email/no-link',
  'collection-email/default',
  'collection-email/generated',
  'collection-email/confirm',
];
/** These keep their light design everywhere. Their readers may never have seen Oggio. */
const alwaysLight = (name: string) => /^(share|collection)-email/.test(name);

async function pictures(page: Page) {
  for (const photo of ['carousels/crafts.jpg', 'carousels/outdoors.jpg', 'collections/summer.jpg'])
    await page.route(new RegExp(`/${photo.split('/')[1]}$`), (route) =>
      route.fulfill({ path: resolve('../docs/mocks/assets', photo) }),
    );
  await page.route('https://oggio.ca/mail/*', (route) => {
    const file = route.request().url().split('/').at(-1)!;
    return route.fulfill({ path: resolve('projects/oggio/public/mail', file) });
  });
}

async function openEmail(page: Page, html: string) {
  await page.setContent(html);
  await page.addStyleTag({ content: fonts });
}

async function openMock(page: Page, name: string, theme: 'light' | 'dark') {
  // The older emails are held to the mocks they were built from.
  const root = name.startsWith('collection-email') ? mocks : shipped;
  const url = pathToFileURL(resolve(root, 'notifications', name + '.html'));
  url.search = `?chrome=0&theme=${theme}`;
  await page.goto(url.toString());
  await page.addStyleTag({ content: fonts });
}

interface Part {
  what: string;
  look: string;
  /** Left, top, width and height, from the corner of the card. */
  place: number[];
  size?: number;
  foot?: boolean;
}

/**
 * What a reader sees, whatever elements draw it: the page, and in the card and under it every filled or outlined
 * box, picture, line and run of text. Only the place of the wordmark is kept, because the email has it as a picture.
 */
function seen(page: Page) {
  return page.evaluate(async () => {
    await document.fonts.ready;
    await Promise.all(Array.from(document.images, (image) => image.decode().catch(() => null)));
    // The mock's buttons fade from one theme to the other.
    await Promise.allSettled(document.getAnimations().map((fade) => fade.finished));
    const [card, under] = ['.email__card, .card', '.email__foot, .foot'].map((name) =>
      document.querySelector(name)!,
    );
    const corner = card.getBoundingClientRect();
    const place = (box: DOMRect) => [box.x - corner.x, box.y - corner.y, box.width, box.height];
    const clear = (colour: string) => /rgba\(.*, 0\)$/.test(colour);
    const behind = (element: Element | null) => {
      let at = element;
      while (at && clear(getComputedStyle(at).backgroundColor)) at = at.parentElement;
      return at ? getComputedStyle(at).backgroundColor : 'nothing';
    };
    const parts: Part[] = [
      {
        what: 'page',
        look: behind(card.parentElement),
        place: [corner.x, 0, document.documentElement.scrollWidth, 0],
      },
    ];
    const lines = new Map<number, Part>();
    const line = (y: number, box: DOMRect, look: string) => {
      const [left, top] = [box.x - corner.x, Math.round(y - corner.y)];
      const known = lines.get(top)?.place ?? [left, top, 0, 1];
      const right = Math.max(left + box.width, known[0] + known[2]);
      const start = Math.min(left, known[0]);
      lines.set(top, { what: 'line', look, place: [start, top, right - start, 1] });
    };

    for (const element of [card, ...card.querySelectorAll('*'), ...under.querySelectorAll('*')]) {
      if (!element.checkVisibility() || element.closest('.visually-hidden')) continue;
      const style = getComputedStyle(element);
      const box = element.getBoundingClientRect();
      if (element.matches('.email__logo, [alt="Oggio"]')) {
        // The picture is cut to its letters, which start 3px below the top of the mock's line.
        const cut = element.matches('.email__logo') ? 3 : 0;
        const [x, y] = place(box);
        parts.push({ what: 'wordmark', look: '', place: [x, y + cut, 0, 0] });
      }
      if (element.closest('.email__logo, [alt="Oggio"]')) continue;
      const radius = Math.min(parseFloat(style.borderTopLeftRadius), Math.round(box.height / 2));
      if (element.localName === 'img') {
        parts.push({ what: 'picture', look: `radius ${radius}`, place: place(box) });
        continue;
      }
      const [top, left, bottom] = [
        style.borderTopWidth,
        style.borderLeftWidth,
        style.borderBottomWidth,
      ].map(parseFloat);
      const fill = behind(element);
      const edge = left && style.borderLeftColor !== fill ? ', edge ' + style.borderLeftColor : '';
      if (edge || !clear(style.backgroundColor)) {
        const look = `${fill}, radius ${radius}${edge}`;
        parts.push({ what: 'box', look, place: place(box) });
      } else if (!left) {
        if (top) line(box.top, box, style.borderTopColor);
        if (bottom) line(box.bottom, box, style.borderBottomColor);
      }
    }
    parts.push(...[...lines.values()].sort((a, b) => a.place[1] - b.place[1]));

    const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
    while (walker.nextNode()) {
      const node = walker.currentNode;
      const parent = node.parentElement!;
      const what = node.textContent!.replace(/\s+/g, ' ').trim();
      const foot = under.contains(node);
      if (!what || !(foot || card.contains(node)) || !parent.checkVisibility()) continue;
      if (parent.closest('.email__logo, .visually-hidden')) continue;
      const range = document.createRange();
      range.selectNodeContents(node);
      const rows = [...range.getClientRects()].filter((row) => row.width > 1);
      const style = getComputedStyle(parent);
      const look = [
        style.fontFamily.split(',')[0].replaceAll('"', ''),
        style.fontSize,
        style.fontWeight,
        style.color,
        style.textDecorationLine,
        `${new Set(rows.map((row) => Math.round(row.y))).size} rows`,
      ];
      const size = parseFloat(style.fontSize);
      parts.push({ what, look: look.join(' '), place: place(rows[0]), size, foot });
    }
    return parts;
  });
}

/** Names each part that looks different, or that is more than a pixel from its place. */
function differences(mock: Part[], email: Part[]) {
  const names = (parts: Part[]) => parts.map((part) => part.what);
  expect(names(email)).toEqual(names(mock));
  const show = ({ look, place }: Part) => `${look} at ${place.map((n) => n.toFixed(1)).join(' ')}`;
  return mock.flatMap((part, i) => {
    const far = part.place.some((n, side) => Math.abs(n - email[i].place[side]) > 1);
    return far || part.look !== email[i].look
      ? [`${part.what}: ${show(part)} in the mock, ${show(email[i])} in the email`]
      : [];
  });
}

const wordmark = (page: Page) =>
  page.getByAltText('Oggio', { exact: true }).filter({ visible: true });

for (const name of emails) {
  test(`${name} looks like its mock in both themes`, async ({ page, context }) => {
    const mock = await context.newPage();
    await Promise.all([pictures(page), pictures(mock)]);
    for (const theme of ['light', 'dark'] as const) {
      const shown = alwaysLight(name) ? 'light' : theme;
      await page.emulateMedia({ colorScheme: theme });
      await openEmail(page, built(name));
      await openMock(mock, name, shown);
      await expect(wordmark(page)).toHaveCount(1);
      const logo = shown === 'dark' ? 'logo-dark' : 'logo';
      await expect(wordmark(page)).toHaveAttribute('src', `https://oggio.ca/mail/${logo}.png`);

      for (const width of [320, 390, 600, 1280]) {
        await Promise.all([page, mock].map((one) => one.setViewportSize({ width, height: 900 })));
        const [drawn, email] = await Promise.all([seen(mock), seen(page)]);
        expect(differences(drawn, email), `${theme}, ${width} px`).toEqual([]);
        // The page is no wider than the screen, and the card no wider than 600px.
        expect(email[0].place[2]).toBe(width);
        expect(email[1].place[2]).toBe(Math.min(width - (width < 576 ? 24 : 48), 600));
      }
    }
  });

  test(`${name} keeps its look in a mail app that leaves things out`, async ({ page }) => {
    await page.route(/^https:/, (route) => route.abort());
    await openEmail(page, built(name));
    const whole = await seen(page);

    // Only what is inside the body arrives, in another page. A dark device can change nothing then.
    const body = /<body[^>]*>(.*)<\/body>/s.exec(built(name))![1];
    await page.emulateMedia({ colorScheme: 'dark' });
    await openEmail(page, `<!doctype html><body style="margin:0;font:13px serif">${body}</body>`);
    expect(await seen(page)).toEqual(whole);
    // Without pictures, the wordmark's name stands in the same place.
    await expect(wordmark(page)).toHaveCount(1);
    expect((await wordmark(page).boundingBox())!.height).toBe(
      name.startsWith('collection-email') ? 27 : 31,
    );
  });

  test(`${name} is easy to read, press and hear`, async ({ page }) => {
    await pictures(page);
    for (const theme of ['light', 'dark'] as const) {
      await page.emulateMedia({ colorScheme: theme });
      await openEmail(page, built(name));
      // The mail app around an email has the page's landmarks.
      const issues = (await accessibilityIssues(page)).filter(
        ([rule]) => !['landmark-one-main', 'region'].includes(String(rule)),
      );
      expect(issues, theme).toEqual([]);
    }
    await expect(page.getByRole('article')).toHaveCount(1);
    await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);

    const small = (await seen(page)).filter(({ size, foot }) => size && !foot && size < 16);
    const allowed = alwaysLight(name)
      ? // Facts, the note and the last words. An address, a date and the way to the page are small print.
        ({ what, size }: Part) =>
          size! >= (/^(https:|View in browser$|[A-Z]{3} \d+ [A-Z]{3} · )/.test(what) ? 12 : 14)
      : ({ what, size }: Part) => size === 14 && /^(Likely|Early look|\d+ June)$/.test(what);
    expect(small.filter((part) => !allowed(part))).toEqual([]);

    for (const button of await page.locator('.main a, .quiet a').all())
      expect((await button.boundingBox())!.height).toBeGreaterThanOrEqual(44);
  });
}

test('each part of an email has its name and its place in the outline', async ({ page }) => {
  await pictures(page);
  await openEmail(page, built('morning-email/likely'));
  await expect(page.getByRole('heading', { level: 2 })).toHaveText([
    'Animal tales storytime Likely',
    'Dinosaur dig and Lego build Likely',
  ]);
  // The tables that only hold the layout together are not read out.
  await expect(page.getByRole('table')).toHaveCount(0);
  for (const title of ['Animal tales storytime', 'Dinosaur dig and Lego build'])
    await expect(page.getByRole('link', { name: 'See the details: ' + title })).toBeVisible();
  const home = page.getByRole('link', { name: 'Oggio', exact: true });
  await expect(home).toHaveAttribute('href', 'https://oggio.ca');

  await openEmail(page, built('sunday-email/default'));
  const days = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];
  await expect(page.getByRole('table').getByRole('rowheader')).toHaveText(
    days.map((day, i) => new RegExp(`^${day}\\s*${15 + i} June$`)),
  );

  await openEmail(page, built('share-email/default'));
  await expect(page.getByRole('table').getByRole('rowheader')).toHaveText([
    'When',
    'Where',
    'Cost',
  ]);
});
