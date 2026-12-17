import { expect, type Page } from '@playwright/test';
import type { Screen } from '../pages/screen';

interface Indicator {
  name: string;
  /** Where the middle of the outline runs, in view coordinates, for each box it surrounds. */
  boxes: { left: number; top: number; right: number; bottom: number; corner: number }[];
}

/** Finds the outline of the focused control. A hidden radio or field draws it on its label. */
function locate(page: Page) {
  return page.evaluate((): Indicator | string | null => {
    const active = document.activeElement as HTMLElement | null;
    if (!active || active === document.body) return null;
    const field = active as HTMLInputElement;
    const label = field.labels?.[0]?.innerText ?? active.innerText;
    const name = (active.ariaLabel || label || active.id || active.localName)
      .replace(/\s+/g, ' ')
      .trim()
      .slice(0, 60);
    for (let host: HTMLElement | null = active; host; host = host.parentElement) {
      const style = getComputedStyle(host);
      const width = parseFloat(style.outlineWidth);
      if (style.outlineStyle === 'none' || !width) continue;
      // The control itself can be invisible, with its card or label drawn in its place.
      if (!host.checkVisibility({ opacityProperty: true }) || host.offsetWidth < 3) continue;
      const middle = parseFloat(style.outlineOffset) + width / 2;
      document.querySelector('[data-ring]')?.removeAttribute('data-ring');
      host.dataset['ring'] = '';
      // A wrapped link has one outline around each of its lines, joined where they touch.
      const boxes = Array.from(host.getClientRects(), (box) => ({
        left: box.left - middle,
        top: box.top - middle,
        right: box.right + middle,
        bottom: box.bottom + middle,
        corner: Math.min(parseFloat(style.borderTopLeftRadius) || 0, box.width / 2, box.height / 2),
      }));
      return { name, boxes };
    }
    return name;
  });
}

/**
 * Compares the page with and without the outline of the focused control, pixel by pixel, and
 * returns how much of each side stands out from what is behind it by at least 3:1. A side that
 * is clipped, covered or too faint scores low.
 */
export async function measureFocusRing(page: Page) {
  const found = await locate(page);
  if (found === null) return null;
  if (typeof found === 'string') return { name: found, fits: 1, sides: { none: 0 } };
  const { name, boxes } = found;
  const view = page.viewportSize()!;
  const pad = 4;
  const left = Math.max(0, Math.floor(Math.min(...boxes.map((box) => box.left)) - pad));
  const top = Math.max(0, Math.floor(Math.min(...boxes.map((box) => box.top)) - pad));
  const right = Math.min(view.width, Math.ceil(Math.max(...boxes.map((box) => box.right)) + pad));
  const bottom = Math.min(
    view.height,
    Math.ceil(Math.max(...boxes.map((box) => box.bottom)) + pad),
  );
  if (right <= left || bottom <= top) return { name, fits: 1, sides: { 'off screen': 0 } };
  const clip = { x: left, y: top, width: right - left, height: bottom - top };
  const shown = await page.screenshot({ clip });
  const style = await page.addStyleTag({
    content: '[data-ring] { outline-color: transparent !important }',
  });
  const hidden = await page.screenshot({ clip });
  await style.evaluate((element) => (element as HTMLElement).remove());

  const sides = await page.evaluate(
    async ({ images, boxes, clip }) => {
      const [a, b] = await Promise.all(
        images.map(async (data) => {
          const bitmap = await createImageBitmap(
            new Blob([Uint8Array.from(atob(data), (char) => char.charCodeAt(0))]),
          );
          const canvas = new OffscreenCanvas(bitmap.width, bitmap.height);
          const context = canvas.getContext('2d')!;
          context.drawImage(bitmap, 0, 0);
          return context.getImageData(0, 0, bitmap.width, bitmap.height);
        }),
      );
      const scale = a.width / clip.width;
      const light = (image: ImageData, x: number, y: number) => {
        const at = (y * image.width + x) * 4;
        const [red, green, blue] = [0, 1, 2].map((i) => {
          const value = image.data[at + i] / 255;
          return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
        });
        return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
      };
      const clear = (viewX: number, viewY: number) => {
        // The outline can land between pixels, so look one device pixel to either side.
        for (const dx of [0, -1, 1]) {
          for (const dy of [0, -1, 1]) {
            const x = Math.round((viewX - clip.x) * scale - 0.5) + dx;
            const y = Math.round((viewY - clip.y) * scale - 0.5) + dy;
            if (x < 0 || y < 0 || x >= a.width || y >= a.height) continue;
            const [one, two] = [light(a, x, y), light(b, x, y)];
            if ((Math.max(one, two) + 0.05) / (Math.min(one, two) + 0.05) >= 3) return true;
          }
        }
        return false;
      };
      const score: Record<string, number> = {};
      boxes.forEach((box, i) => {
        const line = (from: number, to: number, hit: (at: number) => boolean) => {
          const inset = Math.min(box.corner + 4, (to - from) / 2 - 1);
          let [seen, all] = [0, 0];
          for (let at = from + inset; at <= to - inset; at++, all++) if (hit(at)) seen++;
          return all ? Math.round((100 * seen) / all) : 100;
        };
        // Lines of one wrapped link touch, so only their outer edges are drawn.
        const tag = boxes.length > 1 ? ` of line ${i + 1}` : '';
        score['top' + tag] = line(box.left, box.right, (x) => clear(x, box.top));
        score['bottom' + tag] = line(box.left, box.right, (x) => clear(x, box.bottom));
        score['left' + tag] = line(box.top, box.bottom, (y) => clear(box.left, y));
        score['right' + tag] = line(box.top, box.bottom, (y) => clear(box.right, y));
      });
      return score;
    },
    { images: [shown.toString('base64'), hidden.toString('base64')], boxes, clip },
  );
  // The pinned header and tabs take about 180px. A taller panel shows only part of its sides at once.
  const room = view.height - 180;
  const height = Math.max(...boxes.map((box) => box.bottom - box.top));
  return { name, fits: Math.min(1, room / height), sides };
}

/** Tabs through the page from the top and lists every control whose ring is not clear. */
export async function unclearFocus(page: Page, limit = 60) {
  const unclear: string[] = [];
  const visited: string[] = [];
  await page.evaluate(() => {
    // Start from the top, wherever the last click was.
    document.body.tabIndex = -1;
    document.body.focus();
    document.body.removeAttribute('tabindex');
    scrollTo(0, 0);
  });
  let first = '';
  let last = '';
  for (let i = 0; i < limit; i++) {
    await page.keyboard.press('Tab');
    const key = await page.evaluate(() => {
      const active = document.activeElement as HTMLElement | null;
      if (!active || active === document.body) return '';
      active.dataset['stop'] ??= String(Math.random());
      return active.dataset['stop'];
    });
    // A time field keeps focus for several presses, one for each of its parts.
    if (!key || (key === first && key !== last)) break;
    first ||= key;
    last = key;
    const ring = await measureFocusRing(page);
    if (!ring) break;
    visited.push(ring.name);
    const enough = (side: string) => 90 * (/^(left|right)/.test(side) ? ring.fits : 1);
    const faint = Object.entries(ring.sides).filter(([side, seen]) => seen < enough(side));
    // Between the lines of a wrapped link the outline is open on purpose, and a panel taller
    // than the space between the bars cannot show all its edges at once.
    const all = Object.keys(ring.sides).length;
    const most = all > 4 || ring.fits < 1 ? all / 2 : 0;
    if (faint.length > most)
      unclear.push(`${ring.name}: ${faint.map(([side, seen]) => `${side} ${seen}%`).join(', ')}`);
  }
  return { visited, unclear };
}

/** Checks every stop on a page, and that Tab really reached the controls named here. */
export async function expectClearFocus(where: Page | Screen, place: string, reached: string[]) {
  const { visited, unclear } = await unclearFocus('page' in where ? where.page : where);
  expect({ place, unclear }).toEqual({ place, unclear: [] });
  const missed = reached.filter((name) => !visited.some((stop) => stop.startsWith(name)));
  expect({ place, missed, visited }).toEqual({ place, missed: [], visited });
}

/** Checks the control that has focus now, such as a menu item reached with the arrow keys. */
export async function expectClearRing(where: Page | Screen, place: string) {
  const ring = await measureFocusRing('page' in where ? where.page : where);
  expect(ring, place + ' has focus').not.toBeNull();
  const sides: Record<string, number> = ring!.sides;
  expect({ place, faint: Object.entries(sides).filter(([, seen]) => seen < 90) }).toEqual({
    place,
    faint: [],
  });
}
