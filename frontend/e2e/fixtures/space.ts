import { expect, type Locator, type Page } from '@playwright/test';

/** The four review sizes of the space rules (#23, #46). */
export const sizes = [
  [1440, 900],
  [1024, 768],
  [768, 1024],
  [390, 844],
] as const;

export interface SpaceTargets {
  /** The block that holds the screen's content, measured inside its padding. */
  content: Locator;
  /** The main action, which must be visible without scrolling. */
  action: Locator;
  /** A skip link or second footer button, also visible without scrolling. */
  skip?: Locator;
  /** The panel or sidebar beside the content from LG, counted in the content span. */
  shell?: Locator;
  /** The question footer, whose main button is full width and sticky on phones. */
  footer?: Locator;
}

type Box = { x: number; y: number; width: number; height: number };

async function box(locator: Locator): Promise<Box> {
  const found = await locator.boundingBox();
  expect(found, 'element is laid out').not.toBeNull();
  return found!;
}

async function inner(locator: Locator): Promise<Box> {
  return locator.evaluate((el) => {
    const r = el.getBoundingClientRect();
    const s = getComputedStyle(el);
    const [l, rt, t, b] = [s.paddingLeft, s.paddingRight, s.paddingTop, s.paddingBottom].map(
      parseFloat,
    );
    return { x: r.x + l, y: r.y + t, width: r.width - l - rt, height: r.height - t - b };
  });
}

/** Measures what the content inside a block actually uses: the union of its children. */
async function used(locator: Locator): Promise<Box> {
  return locator.evaluate((el) => {
    const rects = [...el.querySelectorAll('*')]
      .filter((child) => {
        const s = getComputedStyle(child);
        return s.visibility !== 'hidden' && s.display !== 'contents';
      })
      .map((child) => child.getBoundingClientRect())
      .filter((r) => r.width > 0 && r.height > 0);
    const left = Math.min(...rects.map((r) => r.left));
    const top = Math.min(...rects.map((r) => r.top));
    const right = Math.max(...rects.map((r) => r.right));
    const bottom = Math.max(...rects.map((r) => r.bottom));
    return { x: left, y: top, width: right - left, height: bottom - top };
  });
}

async function visibleWithoutScrolling(page: Page, target: Locator, name: string) {
  const { width, height } = page.viewportSize()!;
  const b = await box(target);
  expect(b.y, `${name} starts on screen`).toBeGreaterThanOrEqual(0);
  expect(b.y + b.height, `${name} is above the fold`).toBeLessThanOrEqual(height + 0.5);
  expect(b.x + b.width, `${name} fits the width`).toBeLessThanOrEqual(width + 0.5);
}

/** Checks the space rules written in #23 at the page's current viewport. */
export async function expectSpaceRules(page: Page, targets: SpaceTargets) {
  const { width, height } = page.viewportSize()!;
  expect(await page.evaluate(() => scrollY), 'measured from the top').toBe(0);
  await visibleWithoutScrolling(page, targets.action, 'the main action');
  if (targets.skip) await visibleWithoutScrolling(page, targets.skip, 'the skip action');
  const action = await box(targets.action);

  if (width < 768) {
    const content = await inner(targets.content);
    expect(content.x, 'phone gutter').toBeGreaterThanOrEqual(19.5);
    expect(content.x, 'phone gutter').toBeLessThanOrEqual(20.5);
    if (targets.footer) {
      expect(action.width, 'full-width main button').toBeGreaterThanOrEqual(width - 40.5);
      const position = await targets.footer.evaluate((el) => {
        for (let node: Element | null = el; node; node = node.parentElement) {
          const p = getComputedStyle(node).position;
          if (p === 'sticky' || p === 'fixed') return p;
        }
        return 'static';
      });
      expect(['sticky', 'fixed'], 'sticky footer').toContain(position);
    }
  } else if (width < 992) {
    if (targets.footer) {
      expect(action.width, 'tablet main button width').toBeGreaterThanOrEqual(220);
      if (targets.skip) {
        const skip = await box(targets.skip);
        expect(skip.width, 'tablet skip button width').toBeGreaterThanOrEqual(220);
        expect(Math.abs(skip.y - action.y), 'footer buttons side by side').toBeLessThan(2);
      }
      const area = await inner(targets.content);
      const content = await used(targets.content);
      const above = content.y - area.y;
      const below = area.y + area.height - (content.y + content.height);
      expect(below, 'content does not hug the top over an empty bottom').toBeLessThanOrEqual(
        Math.max(above * 1.5, height * 0.2),
      );
    }
  } else {
    const content = await used(targets.content);
    const start = targets.shell ? (await box(targets.shell)).x + (await box(targets.shell)).width : 0;
    const gutter = Math.max(content.x - start, width - (content.x + content.width));
    expect(gutter, 'blank side gutter at most 20% of the width').toBeLessThanOrEqual(width * 0.2);
    expect(start + content.width, 'content spans at least 60% of the width').toBeGreaterThanOrEqual(
      width * 0.6,
    );
  }
}

/** No horizontal scroll at 320 px (L2-085). */
export async function expectNoSidewaysScroll(page: Page) {
  await page.setViewportSize({ width: 320, height: 640 });
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320);
}
