import { expect, type Locator, type Page } from '@playwright/test';
import type { Screen } from '../pages/screen';
import { realZoom } from './real-zoom';

/**
 * The two narrow views a screen must survive (L2-085). At 200% zoom a 1280 × 800 window has
 * 640 × 400 CSS pixels, so that size stands in for zoom. Real zoom is recorded in the test plans.
 */
export const reflowSizes = [
  { name: '320 px', width: 320, height: 640 },
  { name: '200% zoom', width: 640, height: 400 },
] as const;

/** Light and Dark follow the device. Explicit Dark overrides a light device. */
export const appearances = [
  { name: 'Light', device: 'light', chosen: null },
  { name: 'Auto-dark', device: 'dark', chosen: null },
  { name: 'Dark', device: 'light', chosen: 'dark' },
] as const;
export type Appearance = (typeof appearances)[number];

/** Use one size and appearance for every page the test opens. Call before opening a page. */
export async function setView(
  page: Page,
  size: { width: number; height: number },
  appearance: Appearance,
) {
  // A zoomed window already has its size.
  if (!realZoom) await page.setViewportSize({ width: size.width, height: size.height });
  await page.emulateMedia({ colorScheme: appearance.device, reducedMotion: 'reduce' });
  await page.addInitScript(
    (chosen) => chosen && localStorage.setItem('oggio.appearance', chosen),
    appearance.chosen,
  );
}

/** Text that runs off the side of the page, or is cut off by a box that cannot scroll. */
function clippedText(page: Page) {
  return page.evaluate(async () => {
    await document.fonts.ready;
    const cut: string[] = [];
    const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
    let visibleCard: Element | null = null;
    while (walker.nextNode()) {
      const node = walker.currentNode;
      const owner = node.parentElement!;
      const words = node.textContent!.trim();
      if (!words || !owner.checkVisibility({ visibilityProperty: true })) continue;
      if (owner.closest('.sr-only, .visually-hidden, .skip-link, [aria-hidden=true]')) continue;
      // Beside an edit a summary ends in "…" on purpose. Its row opens the whole answer (L2-229).
      if (owner.closest('.row-link--compact')) continue;
      // A pick strip cuts a long title or venue with "…" on purpose, and its tooltip holds it whole (L2-033).
      if (
        getComputedStyle(owner).textOverflow === 'ellipsis' &&
        owner.getAttribute('title')?.includes(words)
      )
        continue;
      // Inspect every line of both cards at its snap position, including the one left offscreen
      // after the last keyboard action. An unreachable card still fails the same clipping check.
      const card = owner.closest('og-today-pick, .cards > li');
      if (card && card !== visibleCard) {
        visibleCard = card;
        card.scrollIntoView({ block: 'nearest', inline: 'start', behavior: 'instant' });
      }
      const range = document.createRange();
      range.selectNodeContents(node);
      for (const line of range.getClientRects()) {
        let [left, right, top, bottom] = [0, innerWidth, -Infinity, Infinity];
        for (let box: Element | null = owner; box; box = box.parentElement) {
          // An open dialog sits on top and scrolls itself, while the page behind it is locked.
          if (box === document.documentElement && owner.closest('dialog[open]')) continue;
          const { overflowX, overflowY } = getComputedStyle(box);
          const edge = box.getBoundingClientRect();
          if (/hidden|clip/.test(overflowX)) {
            left = Math.max(left, edge.left);
            right = Math.min(right, edge.right);
          }
          if (/hidden|clip/.test(overflowY)) {
            top = Math.max(top, edge.top);
            bottom = Math.min(bottom, edge.bottom);
          }
        }
        // A line box is taller than its letters, so allow for the space around them.
        const slack = line.height * 0.2;
        if (
          line.left < left - 1 ||
          line.right > right + 1 ||
          line.top < top - slack ||
          line.bottom > bottom + slack
        )
          cut.push(words.slice(0, 50));
      }
    }
    return [...new Set(cut)];
  });
}

/** Each action can take focus by keyboard and then shows in full, with nothing over it. */
async function hiddenParts(action: Locator) {
  await action.focus();
  return action.evaluate(async (element) => {
    await new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done)));
    const box = element.getBoundingClientRect();
    // At 4px from the top, a 52px pill's rounded edge starts just over 12px in.
    const radius = Math.min(
      box.height / 2,
      parseFloat(getComputedStyle(element).borderTopLeftRadius),
    );
    const inset = radius > 24 ? 14 : 12;
    const [x1, x2, y1, y2] = [box.left + inset, box.right - inset, box.top + 4, box.bottom - 4];
    const points = {
      middle: [(x1 + x2) / 2, (y1 + y2) / 2],
      'top middle': [(x1 + x2) / 2, y1],
      'bottom middle': [(x1 + x2) / 2, y2],
      'top left': [x1, y1],
      'top right': [x2, y1],
      'bottom left': [x1, y2],
      'bottom right': [x2, y2],
    };
    const hidden = Object.entries(points)
      .filter(([, [x, y]]) => {
        const hit = document.elementFromPoint(x, y);
        // A radio is round, and its label takes a press on the corners.
        return !element.contains(hit) && hit?.closest('label')?.control !== element;
      })
      .map(([name]) => name);
    return document.activeElement === element ? hidden : ['cannot take focus', ...hidden];
  });
}

/** Nothing scrolls sideways or is cut off, and every copy of each action can be used. */
export async function expectReflow(
  screen: Screen,
  place: string,
  actions: Record<string, Locator>,
) {
  const { page } = screen;
  for (const [name, action] of Object.entries(actions)) {
    const shown = action.filter({ visible: true });
    await expect(shown.first(), `${place}: ${name}`).toBeVisible();
    for (const copy of await shown.all())
      expect(await hiddenParts(copy), `${place}: hidden parts of ${name}`).toEqual([]);
  }
  // A window with a scrollbar has less room than its width.
  const spill = await page.evaluate(
    () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
  );
  expect(spill, `${place}: sideways scroll`).toBe(0);
  expect(await clippedText(page), `${place}: clipped text`).toEqual([]);
}

/** Words that are not a control, such as a confidence label, can be scrolled clear of any bar. */
export async function expectReadable(words: Locator, place: string) {
  await expect(words.first(), place).toBeVisible();
  const covered = await words.evaluateAll((elements) =>
    elements
      .filter((element) => element.checkVisibility())
      .filter((element) => {
        element.scrollIntoView({ block: 'center', inline: 'nearest', behavior: 'instant' });
        const { left, right, top, bottom } = element.getBoundingClientRect();
        const hit = document.elementFromPoint((left + right) / 2, (top + bottom) / 2);
        const inView = left >= 0 && right <= innerWidth && top >= 0 && bottom <= innerHeight;
        return !inView || !(element.contains(hit) || hit?.contains(element));
      })
      .map((element) => element.textContent!.trim()),
  );
  expect(covered, `${place}: words out of view or covered`).toEqual([]);
}
