// The pictures of the logo: the app icons, the link preview, the emails' logo (L2-189) and the README's logo (L2-079).
// They can't use the stylesheet, so this draws them from the design tokens and the app's own typefaces.
//   node tools/brand-pictures.mjs    after changing a brand colour or the mark
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const web = join(root, 'frontend');
const { chromium } = createRequire(join(web, 'package.json'))('@playwright/test');
const tokens = readFileSync(join(root, 'docs/design-system/tokens/tokens.css'), 'utf8');
const typeface = (family, slug) => {
  const data = readFileSync(join(web, `node_modules/@fontsource-variable/${slug}/files/${slug}-latin-wght-normal.woff2`), 'base64');
  return `@font-face{font-family:"${family}";font-weight:100 1000;src:url(data:font/woff2;base64,${data}) format("woff2")}`;
};
const style = `${tokens}
${typeface('Fredoka', 'fredoka')}
${typeface('DM Sans', 'dm-sans')}
body { margin: 0; }
svg { display: block; }
.wordmark { display: inline-flex; align-items: baseline; font: 600 1em/1 var(--font-family-brand); letter-spacing: var(--letter-spacing-brand); white-space: nowrap; }
.wordmark svg { width: 0.555em; height: 0.555em; margin-left: 0.02em; translate: 0 0.012em; }
.centred { display: grid; place-items: center; height: 100vh; }
/* The dot of the i and the tails of the g sit low in their line. Centre what shows. */
.centred .wordmark { translate: 0 -0.114em; }
.mail { position: absolute; top: -9px; }
/* Some mail apps darken the card and leave the picture. A white edge keeps the dark letters readable there. */
.edged { filter: drop-shadow(3px 0 #fff) drop-shadow(-3px 0 #fff) drop-shadow(0 3px #fff) drop-shadow(0 -3px #fff); }`;

const circles = (ring, line, dot, centre) =>
  `<circle cx="50" cy="50" r="${ring}" fill="none" stroke="currentColor" stroke-width="${line}"/><circle cx="50" cy="50" r="${dot}" fill="${centre}"/>`;
const square = (inside) => `<svg viewBox="0 0 100 100" aria-hidden="true">${inside}</svg>`;
// The same numbers as the wordmark and BrandMark in @oggio/components.
const mark = square(circles(41.5, 17, 15, 'var(--color-brand-dot)'));
// The app icon on the design's Logo Sheet. A phone cuts the corners of its picture itself.
const icon = (ink) => circles(25, 10.5, 9, ink);
const wordmark = (size, colour) => `<span class="wordmark" style="font-size:${size}px;color:${colour}">oggi${mark}</span>`;
// The 30px wordmark at three times its size, cut to the 72 by 31px that its letters fill.
const mail = (colour, edge = '') => `<div class="mail ${edge}">${wordmark(90, colour)}</div>`;

const preview = `<style>
  .preview { position: relative; height: 630px; overflow: hidden; background: var(--palette-cream); color: var(--palette-ink); font-family: var(--font-family-sans); }
  .preview > * { position: absolute; left: 80px; margin: 0; }
  .preview h1 { top: 252px; font: 600 80px/1.2 var(--font-family-brand); }
  .preview p { top: 366px; width: 720px; color: var(--palette-ink-soft); font-size: 34px; line-height: 46px; }
  .preview small { top: 526px; color: var(--palette-sun-deep); font-size: 28px; font-weight: 600; line-height: 36px; }
  .preview .mark { top: 35px; left: 790px; width: 560px; color: var(--palette-sun-wash); }
</style>
<div class="preview">
  <div style="top:77px">${wordmark(112, 'var(--palette-ink)')}</div>
  <h1>Events in the GTA</h1>
  <p>One or two local outings that fit your family’s interests and schedule.</p>
  <small>oggio.ca</small>
  <div class="mark">${mark}</div>
</div>`;

const pictures = [
  ['frontend/projects/oggio/public/apple-touch-icon.png', 180, 180,
    `<div style="height:100vh;background:var(--palette-sun);color:var(--palette-cream)">${square(icon('var(--palette-ink)'))}</div>`],
  ['frontend/projects/oggio/public/og-image.png', 1200, 630, preview],
  ['frontend/projects/oggio/public/mail/logo.png', 216, 93, mail('var(--palette-ink)', 'edged')],
  ['frontend/projects/oggio/public/mail/logo-dark.png', 216, 93, mail('var(--palette-cream)')],
  ['docs/assets/oggio.png', 768, 360, `<div class="centred">${wordmark(298, 'var(--palette-ink)')}</div>`],
  ['docs/assets/oggio-dark.png', 768, 360, `<div class="centred">${wordmark(298, 'var(--palette-cream)')}</div>`],
];

mkdirSync(join(web, 'projects/oggio/public/mail'), { recursive: true });
const browser = await chromium.launch();
const page = await browser.newPage({ colorScheme: 'light' });
for (const [file, width, height, html] of pictures) {
  await page.setViewportSize({ width, height });
  await page.setContent(`<!doctype html><html lang="en"><style>${style}</style><body>${html}</body></html>`);
  await page.evaluate(() => document.fonts.ready);
  await page.screenshot({ path: join(root, file), omitBackground: true });
  console.log(file);
}
const [violet, cream, ink] = await page.evaluate(() =>
  ['sun', 'cream', 'ink'].map((name) => getComputedStyle(document.documentElement).getPropertyValue('--palette-' + name)));
await browser.close();

const favicon = 'frontend/projects/oggio/public/favicon.svg';
writeFileSync(join(root, favicon), `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100">
  <rect width="100" height="100" rx="23" fill="${violet}"/>
  ${icon(ink).replace('currentColor', cream).replace('/><', '/>\n  <')}
</svg>
`);
console.log(favicon);
