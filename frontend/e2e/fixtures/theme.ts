import { expect } from '@playwright/test';
import { readFileSync } from 'node:fs';
import type { Screen } from '../pages/screen';

const source = '../docs/design-system/tokens/';
const css = readFileSync(source + 'tokens.css', 'utf8');
const { pairs } = JSON.parse(readFileSync(source + 'contrast-pairs.json', 'utf8')) as {
  pairs: { fg: string; bg: string; min: number }[];
};

/** The semantic colours declared directly under one selector of tokens.css. */
function declared(selector: string) {
  const start = css.indexOf(selector + ' {');
  const block = css.slice(start, css.indexOf('\n}', start));
  return new Map(
    Array.from(block.matchAll(/(--color-[\w-]+):\s*([^;]+);/g), ([, name, value]) => [name, value]),
  );
}
const palette = {
  light: declared(':root, [data-theme="light"]'),
  dark: declared('[data-theme="dark"]'),
};
/** The landscape keeps the same paint by day and night. */
const drawn = /^--color-illo-(sun|orange|bark|blush|pine|meadow|trail|lime)$/;

const channels = (colour: string) => colour.match(/[\d.]+/g)!.map(Number);

/** A translucent surface, such as the bottom bar, as it looks over the page behind it. */
function over(colour: string, page: string) {
  const [r, g, b, alpha = 1] = channels(colour);
  const behind = channels(page);
  return `rgb(${[r, g, b].map((part, i) => part * alpha + behind[i] * (1 - alpha)).join(', ')})`;
}

function luminance(colour: string) {
  const [r, g, b, alpha = 1] = channels(colour);
  expect(alpha, colour + ' is opaque').toBe(1);
  const [red, green, blue] = [r, g, b].map((part) => {
    const value = part / 255;
    return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
}

/** Checks the colours, their contrast, the reported scheme and the logo for one theme. */
export async function expectTheme(screen: Screen, theme: 'light' | 'dark') {
  await expect.poll(() => screen.colourScheme()).toBe(theme);

  const names = [...palette.light.keys()];
  const fixed = names.filter((name) => !palette.dark.has(name));
  expect(
    fixed.filter((name) => !drawn.test(name)),
    'colours without a dark value',
  ).toEqual([]);
  const wanted = names.map((name) => palette[theme].get(name) ?? palette.light.get(name)!);
  const actual = await screen.paint(names.map((name) => `var(${name})`));
  const expected = await screen.paint(wanted);
  expect(Object.fromEntries(names.map((name, i) => [name, actual[i]]))).toEqual(
    Object.fromEntries(names.map((name, i) => [name, expected[i]])),
  );

  const tested = await screen.paint(pairs.flatMap(({ fg, bg }) => [`var(${fg})`, `var(${bg})`]));
  const [page] = await screen.paint(['var(--color-bg-canvas)']);
  const faint = pairs.flatMap(({ fg, bg, min }, i) => {
    const [a, b] = [luminance(tested[2 * i]), luminance(over(tested[2 * i + 1], page))];
    const ratio = (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
    return ratio < min ? [`${fg} on ${bg}: ${ratio.toFixed(2)} of ${min}`] : [];
  });
  expect(faint).toEqual([]);
  await expectLogo(screen, theme);
}

/** The ring follows the letters, which are navy by day and pale by night. The dot is always hot pink. */
export async function expectLogo(screen: Screen, theme: 'light' | 'dark') {
  const ring = theme === 'dark' ? 'rgb(245, 242, 255)' : 'rgb(0, 43, 128)';
  let logos: { ring: string; dot: string }[] = [];
  await expect.poll(async () => (logos = await screen.logos()).length).toBeGreaterThan(0);
  for (const logo of logos) expect(logo).toEqual({ ring, dot: 'rgb(255, 93, 216)' });
}
