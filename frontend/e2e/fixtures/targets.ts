import { expect, type Page } from '@playwright/test';
import type { Screen } from '../pages/screen';

export interface Target {
  name: string;
  width: number;
  height: number;
}

/**
 * The area of every visible control that a press would reach, found by asking the browser what is
 * at each point out from the middle of the control. That counts a label, or an invisible margin
 * added for touch, and leaves out any part covered by a neighbour, a bar or the screen's edge.
 * Disabled controls are left out, because they take no press.
 */
export function measureTargets(page: Page) {
  return page.evaluate(async () => {
    await document.fonts.ready;
    const entering = document
      .getAnimations()
      .filter((animation) => Number(animation.effect?.getComputedTiming().endTime) <= 1000);
    await Promise.allSettled(entering.map((animation) => animation.finished));
    const kinds =
      'a[href], button, input:not([type=hidden]), select, textarea, summary, [role=tab], [role=menuitem]';
    // An open dialog, menu or panel covers what is behind it until it closes.
    const layers = document.querySelectorAll('dialog[open], :popover-open, [role=menu]');
    const top = [...layers].filter((layer) => layer.checkVisibility()).at(-1) ?? document;
    const own = (control: Element, hit: Element | null) => {
      if (!hit) return false;
      const nearest = hit.closest(kinds);
      if (nearest) return nearest === control;
      const label = hit.closest('label');
      return !!label && [...((control as HTMLInputElement).labels ?? [])].includes(label);
    };
    const found: { name: string; width: number; height: number }[] = [];
    for (const control of top.querySelectorAll<HTMLElement>(kinds)) {
      if (control.matches(':disabled') || control.closest('[inert], [aria-hidden=true]')) continue;
      const label = (control as HTMLInputElement).labels?.[0];
      // A hidden native radio is pressed through its label.
      const native = control.getBoundingClientRect();
      const shown = native.width > 1 && native.height > 1 ? control : label;
      if (!shown?.checkVisibility({ visibilityProperty: true })) continue;
      shown.scrollIntoView({ block: 'center', inline: 'center', behavior: 'instant' });
      // The skip link waits off the screen until it has focus.
      const waiting = shown.getBoundingClientRect().bottom <= 0;
      const focused = document.activeElement as HTMLElement | null;
      if (waiting) {
        control.focus();
        await Promise.allSettled(shown.getAnimations().map((animation) => animation.finished));
        // It stays away after a mouse press, when nobody is moving by keyboard.
        if (shown.getBoundingClientRect().bottom <= 0) continue;
      }
      // A link that wraps has a box per line; measure the first.
      const box = shown.getClientRects()[0];
      if (!box || box.width <= 1 || box.height <= 1) continue;
      const x = box.left + box.width / 2;
      const y = box.top + box.height / 2;
      const reach = (dx: number, dy: number) => {
        let distance = 0;
        while (
          distance < 44 &&
          own(
            control,
            document.elementFromPoint(x + dx * (distance + 0.5), y + dy * (distance + 0.5)),
          )
        )
          distance += 0.5;
        return distance;
      };
      // A wrapping label's text includes the whole option list. Only its caption names the menu.
      const caption =
        control instanceof HTMLSelectElement
          ? label?.textContent?.replace(control.textContent ?? '', '')
          : label?.textContent;
      const name = control.ariaLabel || caption || control.innerText || control.title;
      found.push({
        name: name.replace(/\s+/g, ' ').trim().slice(0, 50) + ` <${control.localName}>`,
        width: reach(-1, 0) + reach(1, 0),
        height: reach(0, -1) + reach(0, 1),
      });
      if (waiting) {
        control.blur();
        focused?.focus();
        // Let it slide away, or it covers the next control while that is measured.
        await Promise.allSettled(shown.getAnimations().map((animation) => animation.finished));
      }
    }
    return found;
  });
}

// The edges fall between the half-pixel steps, so allow one step each way.
const isSmall = ({ width, height }: Target) => width < 43 || height < 43;

/** Every control in view is at least 44 by 44 CSS px, and the named ones are among them. */
export async function expectFullTargets(screen: Screen, place: string, named: string[]) {
  let targets: Target[] = [];
  const names = () => targets.map((target) => target.name.replace(/ <\w+>$/, ''));
  // The named controls say when the screen is ready, so a late one is waited for.
  await expect
    .poll(async () => {
      targets = await measureTargets(screen.page);
      return names();
    }, place)
    .toEqual(expect.arrayContaining(named));
  // A picture or message that arrives midway moves controls, so check a short one again at rest.
  if (targets.some(isSmall)) {
    await screen.page.waitForTimeout(500);
    targets = await measureTargets(screen.page);
  }
  expect.soft(names(), place).toEqual(expect.arrayContaining(named));
  const small = targets
    .filter(isSmall)
    .map(({ name, width, height }) => `${name} ${width} x ${height}`);
  expect.soft(small, place).toEqual([]);
}
