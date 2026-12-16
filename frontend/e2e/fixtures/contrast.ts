import { expect, type Page } from '@playwright/test';
import type { Screen } from '../pages/screen';

/**
 * Reads the colours each element is drawn with, as the browser resolved them, and lists every pair
 * below the WCAG AA ratio: 4.5:1 for text, 3:1 for large text and for the edge of a control.
 * Colours are blended through transparency, so faded text counts as it looks. Disabled controls
 * are left out, as WCAG does. `checked` names what was measured, so an empty page cannot pass.
 */
export function measureContrast(page: Page, options: { icons?: boolean; largeText?: number } = {}) {
  return page.evaluate(async ({ icons, largeText }) => {
    await document.fonts.ready;
    const entering = document
      .getAnimations()
      .filter((animation) => Number(animation.effect?.getComputedTiming().endTime) <= 1000);
    await Promise.allSettled(entering.map((animation) => animation.finished));
    type Colour = [number, number, number, number];
    const brush = new OffscreenCanvas(1, 1).getContext('2d', { willReadFrequently: true })!;
    const read = (value: string): Colour => {
      brush.clearRect(0, 0, 1, 1);
      brush.fillStyle = value;
      brush.fillRect(0, 0, 1, 1);
      const [r, g, b, a] = brush.getImageData(0, 0, 1, 1).data;
      return [r, g, b, a / 255];
    };
    const over = (top: Colour, under: Colour, fade = 1): Colour => {
      const alpha = top[3] * fade;
      const mix = (i: number) => top[i] * alpha + under[i] * (1 - alpha);
      return [mix(0), mix(1), mix(2), 1];
    };
    const luminance = (colour: Colour) => {
      const [r, g, b] = colour.slice(0, 3).map((part) => {
        const value = part / 255;
        return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
      });
      return 0.2126 * r + 0.7152 * g + 0.0722 * b;
    };
    const ratio = (a: Colour, b: Colour) => {
      const [x, y] = [luminance(a), luminance(b)];
      return (Math.max(x, y) + 0.05) / (Math.min(x, y) + 0.05);
    };
    /** What is painted behind an element, from its nearest solid ancestor up. */
    const behind = (element: Element | null): Colour => {
      const layers: Colour[] = [];
      for (let at = element; at; at = at.parentElement) {
        const colour = read(getComputedStyle(at).backgroundColor);
        if (colour[3] > 0) layers.push(colour);
        // The top layer holds dialogs and panels, so the page is not their background.
        if (colour[3] === 1) break;
      }
      return layers.reduceRight((under, layer) => over(layer, under), read('canvas'));
    };
    const fadeOf = (element: Element) => {
      let fade = 1;
      for (let at: Element | null = element; at; at = at.parentElement)
        fade *= Number(getComputedStyle(at).opacity);
      return fade;
    };
    const skip = (element: Element) =>
      !element.checkVisibility({ visibilityProperty: true, opacityProperty: true }) ||
      !!element.closest(
        ':disabled, [aria-disabled=true], [inert], label:has(:disabled), .sr-only',
      ) ||
      !!document.querySelector('dialog[open]')?.matches(':modal') !==
        !!element.closest('dialog[open]');
    const dark = getComputedStyle(document.documentElement).colorScheme === 'dark';
    const faint: string[] = [];
    const checked: string[] = [];
    const tidy = (text: string) => text.replace(/\s+/g, ' ').trim().slice(0, 40);
    const note = (kind: string, name: string, found: number, needed: number) => {
      checked.push(name);
      if (found < needed - 0.005) faint.push(`${kind} "${name}" ${found.toFixed(2)} of ${needed}`);
    };
    for (const element of document.body.querySelectorAll<HTMLElement>('*')) {
      if (icons && element.matches('og-icon svg, .cars svg') && !skip(element)) {
        const style = getComputedStyle(element);
        const under = behind(element);
        const colour = style.stroke === 'none' ? style.color : style.stroke;
        const name =
          element.closest('og-icon')?.getAttribute('name') ||
          element.parentElement?.className ||
          'symbol';
        // An unchecked choice reserves a space for the transparent check mark.
        const ink = read(colour);
        if (ink[3] > 0) note('icon', name, ratio(over(ink, under, fadeOf(element)), under), 3);
      }
      if (element.closest('svg') || skip(element)) continue;
      const style = getComputedStyle(element);
      const field = element as HTMLInputElement;
      const typed = element.matches(
        'input:not([type=radio], [type=checkbox], [type=range]), textarea',
      );
      const own = typed
        ? field.value || field.placeholder
        : [...element.childNodes]
            .filter((node) => node.nodeType === Node.TEXT_NODE)
            .map((node) => node.textContent)
            .join(' ');
      if (tidy(own)) {
        const empty = typed && !field.value;
        const text = empty ? getComputedStyle(element, '::placeholder') : style;
        const size = parseFloat(style.fontSize);
        const large = size >= 24 || (size >= 18.66 && Number(style.fontWeight) >= 700);
        const under = behind(element);
        const shown = over(
          read(text.color),
          under,
          fadeOf(element) * (empty ? Number(text.opacity) : 1),
        );
        note(
          empty ? 'placeholder' : 'text',
          tidy(own),
          ratio(shown, under),
          large ? (largeText ?? 3) : 4.5,
        );
      }
      // A control is found by its edge: the border, or the fill where there is none.
      const control = element.matches(
        'input:not([type=range]), select, textarea, .chip:not(span), .option-card, .btn, .pill, ' +
          '.drop, .seg, .appearance, .device, .cal__day',
      );
      // The light theme asks this of fields alone (L2-080.2).
      const asked = dark || element.matches('input, select, textarea');
      if (control && asked && Number(style.opacity) > 0) {
        const outside = behind(element.parentElement);
        const native =
          element.matches('[type=radio], [type=checkbox]') && style.appearance !== 'none';
        // A one pixel inner shadow draws a border too.
        const line = /^(.+?\)) 0px 0px 0px 1px inset$/.exec(style.boxShadow)?.[1];
        const drawn =
          line ?? (parseFloat(style.borderTopWidth) > 0 ? style.borderTopColor : 'transparent');
        const bordered = read(drawn)[3] > 0;
        const filled = read(style.backgroundColor)[3] > 0;
        if (!native && (bordered || filled)) {
          const edge = over(read(drawn), outside);
          const fill = over(read(style.backgroundColor), outside);
          const best = Math.max(bordered ? ratio(edge, outside) : 0, ratio(fill, outside));
          const name =
            field.labels?.[0]?.textContent || element.ariaLabel || element.textContent || '';
          note('edge', tidy(name) + ' ' + (element.classList[0] ?? element.localName), best, 3);
        }
      }
    }
    return { faint: [...new Set(faint)], checked };
  }, options);
}

/** Text passes in both themes, and the named text or controls were among what was measured. */
export async function expectContrast(screen: Screen, place: string, named: string[]) {
  let faint: string[] = [];
  // The named words say when the screen is ready, so late ones are waited for.
  await expect
    .poll(async () => {
      const measured = await measureContrast(screen.page);
      faint = measured.faint;
      return measured.checked;
    }, place)
    .toEqual(expect.arrayContaining(named));
  expect.soft(faint, place).toEqual([]);
}
