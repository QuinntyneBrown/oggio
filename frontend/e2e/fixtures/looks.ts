import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { expect, type Page } from '@playwright/test';
import { fonts, shipped } from './visual';

/** One thing a family sees: a box, a drawing, a run of text, a typed value or a slider. */
interface Part {
  what: string;
  look: string;
  /** Left, top, width and height, from the corner of its area. */
  place: number[];
}

/** Open a finished mock from `references`, in one theme and without the bar that only mocks have. */
export async function openMock(page: Page, name: string, theme: 'light' | 'dark') {
  const url = pathToFileURL(resolve(shipped, name + '.html'));
  url.search = `?chrome=0&theme=${theme}`;
  await page.goto(url.toString());
  await page.addStyleTag({ content: fonts });
}

/**
 * Everything seen in some areas of a page, whatever elements draw it. Straight and curly apostrophes
 * count as the same letter, because the app still writes most of them straight.
 */
export function looks(page: Page, ...areas: string[]): Promise<Part[]> {
  return page.evaluate(async (areas) => {
    // What follows a resize, such as the height the header passes on, is in place a frame later.
    const frame = () => new Promise((done) => requestAnimationFrame(done));
    await frame();
    await frame();
    await document.fonts.ready;
    await Promise.allSettled(document.getAnimations().map((change) => change.finished));
    const parts: Part[] = [];
    const round = (n: number) => Math.round(n * 100) / 100;

    for (const name of areas) {
      const area = document.querySelector(name)!;
      const corner = area.getBoundingClientRect();
      const add = (what: string, look: (string | number | false)[], box: DOMRect) => {
        const place = [box.x - corner.x, box.y - corner.y, box.width, box.height].map(round);
        parts.push({ what, look: look.filter(Boolean).join(', '), place });
      };
      // Either page may scroll inside this area, so its height is that of everything in it.
      parts.push({ what: name, look: '', place: [corner.x, 0, corner.width, area.scrollHeight] });

      const clear = (colour: string) => /(^transparent|, 0\)| \/ 0\))$/.test(colour);
      /** The colour an element stands on. */
      const ground = (element: Element) => {
        for (let at = element.parentElement; at; at = at.parentElement) {
          const { backgroundColor } = getComputedStyle(at);
          if (!clear(backgroundColor)) return backgroundColor;
        }
        return '';
      };
      /** How faint an element is, together with everything it sits in. */
      const strength = (element: Element) => {
        let shown = 1;
        for (let at: Element | null = element; at && area.contains(at); at = at.parentElement)
          shown *= Number(getComputedStyle(at).opacity);
        return round(shown);
      };
      const hidden = (element: Element) =>
        !element.checkVisibility() || !!element.closest('.sr-only, .visually-hidden, option');
      const faint = (element: Element) => strength(element) < 1 && 'opacity ' + strength(element);

      for (const element of area.querySelectorAll('*')) {
        if (hidden(element) || !strength(element)) continue;
        const style = getComputedStyle(element);
        const box = element.getBoundingClientRect();
        if (element instanceof SVGElement) {
          if (!(element instanceof SVGSVGElement)) continue;
          const strokes = [...element.querySelectorAll('path, circle, rect')].map((shape) => {
            const paint = getComputedStyle(shape);
            const line = shape.getAttribute('d') ?? '';
            const size = ['x', 'y', 'width', 'height', 'cx', 'cy', 'r', 'rx']
              .filter((key) => shape.hasAttribute(key))
              .map((key) => key + Number(shape.getAttribute(key)).toFixed(1));
            const dash = paint.strokeDasharray;
            const colours = [paint.stroke, paint.fill, dash].filter((value) => value !== 'none');
            return { drawn: line + size.join(' '), colours: colours.join(' ') };
          });
          const turned = element.getScreenCTM()!.a < 0 && 'turned';
          const colours = [...new Set(strokes.map((stroke) => stroke.colours))];
          const drawn = strokes.map((stroke) => stroke.drawn).join('');
          add('drawing ' + drawn, [...colours, style.strokeWidth, turned, faint(element)], box);
          continue;
        }
        const edge = parseFloat(style.borderTopWidth) > 0 && !clear(style.borderTopColor);
        const shadow = style.boxShadow !== 'none' && style.boxShadow;
        const filled = !clear(style.backgroundColor);
        // Without an edge or a shadow, a box in the colour it stands on cannot be seen.
        const stands = filled && style.backgroundColor !== ground(element);
        if ((edge || shadow || stands) && box.width && box.height)
          add(
            'box',
            [
              filled && style.backgroundColor,
              'radius ' +
                Math.min(parseFloat(style.borderTopLeftRadius), Math.round(box.height / 2)),
              edge && [style.borderTopWidth, style.borderTopStyle, style.borderTopColor].join(' '),
              shadow,
              faint(element),
            ],
            box,
          );
        if (!(element instanceof HTMLInputElement)) continue;
        if (element.type === 'range') {
          const marks = [...(element.list?.options ?? [])].map((mark) => mark.value).join(' ');
          add('slider ' + element.value, [style.accentColor, 'marks at ' + marks], box);
        } else {
          const { color } = element.value ? style : getComputedStyle(element, '::placeholder');
          const left = parseFloat(style.borderLeftWidth) + parseFloat(style.paddingLeft);
          const inside = new DOMRect(box.x + left, box.y, box.width - 2 * left, box.height);
          const font = [style.fontFamily.split(',')[0], style.fontSize, style.fontWeight, color];
          add('typed ' + (element.value || element.placeholder), [font.join(' ')], inside);
        }
      }

      const texts = document.createTreeWalker(area, NodeFilter.SHOW_TEXT);
      while (texts.nextNode()) {
        const node = texts.currentNode as Text;
        const parent = node.parentElement!;
        if (!node.data.trim() || hidden(parent) || !strength(parent)) continue;
        if (node.data.includes('’')) node.data = node.data.replaceAll('’', "'");
        const range = document.createRange();
        range.selectNodeContents(node);
        const rows = [...range.getClientRects()].filter((row) => row.width > 1);
        const left = Math.min(...rows.map((row) => row.left));
        const right = Math.max(...rows.map((row) => row.right));
        const box = new DOMRect(left, rows[0].top, right - left, rows.at(-1)!.bottom - rows[0].top);
        const style = getComputedStyle(parent);
        const line = style.textDecorationLine;
        const words = node.data.replace(/\s+/g, ' ').trim();
        add(
          style.textTransform === 'uppercase' ? words.toUpperCase() : words,
          [
            [style.fontFamily.split(',')[0], style.fontSize, style.fontWeight, style.color].join(
              ' ',
            ),
            line !== 'none' && line,
            faint(parent),
          ],
          box,
        );
      }
    }
    return parts;
  }, areas);
}

/** Names each thing that only one page has, that looks different, or that is over a pixel from its place. */
export function differences(mock: Part[], app: Part[]) {
  const show = ({ look, place }: Part) => `${look || 'is'} at ${place.join(' ')}`;
  const away = (one: Part, other: Part) =>
    Math.max(...one.place.map((n, side) => Math.abs(n - other.place[side])));
  const left = [...app];
  const found = mock.flatMap((part) => {
    const near = left
      .filter((other) => other.what === part.what)
      .sort((a, b) => away(part, a) - away(part, b))[0];
    if (!near) return [`${part.what}: ${show(part)} only in the mock`];
    left.splice(left.indexOf(near), 1);
    return away(part, near) > 1 || part.look !== near.look
      ? [`${part.what}: ${show(part)} in the mock, ${show(near)} in the app`]
      : [];
  });
  return [...found, ...left.map((part) => `${part.what}: ${show(part)} only in the app`)];
}

/** Hold areas of the app to the same areas of its mock. Give each area as a selector both pages share. */
export async function expectSameLook(mock: Page, app: Page, areas: string[], at: string) {
  const [drawn, built] = [await looks(mock, ...areas), await looks(app, ...areas)];
  expect(drawn.length, 'The mock has the areas').toBeGreaterThan(areas.length);
  expect(differences(drawn, built), at).toEqual([]);
}
