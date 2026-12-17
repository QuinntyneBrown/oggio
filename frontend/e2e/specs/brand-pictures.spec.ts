// Acceptance Test
// Traces to: L2-079, L2-189
// Description: The app icon is the design's, and every picture of the logo keeps the logo's own colours.
import { readFile } from 'node:fs/promises';
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/pages';

const violet = '#7e2ee9';
const wash = '#eee3ff';
const cream = '#f8f6ff';
const ink = '#002b80';
const pink = '#ff5dd8';

type Point = [x: number, y: number];

/** The size of a PNG, and its colour at each named point. */
const sample = (page: Page, picture: Buffer, points: Record<string, Point>) =>
  page.evaluate(
    async ({ data, points }) => {
      const reply = await fetch('data:image/png;base64,' + data);
      const image = await createImageBitmap(await reply.blob());
      const brush = new OffscreenCanvas(image.width, image.height).getContext('2d')!;
      brush.drawImage(image, 0, 0);
      const colour = ([x, y]: [number, number]) => {
        const [r, g, b, alpha] = brush.getImageData(x, y, 1, 1).data;
        return alpha
          ? '#' + [r, g, b].map((value) => value.toString(16).padStart(2, '0')).join('')
          : 'clear';
      };
      const named = Object.entries(points).map(([name, point]) => [name, colour(point)]);
      return { size: [image.width, image.height], ...Object.fromEntries(named) };
    },
    { data: picture.toString('base64'), points },
  );

test('the app icon is the mark on violet, with the room the design leaves around it', async ({
  page,
  request,
}) => {
  await page.setContent(await (await request.get('/favicon.svg')).text());
  const [ring, dot] = [page.locator('circle').first(), page.locator('circle').last()];
  await expect(page.locator('rect')).toHaveAttribute('rx', '23');
  await expect(page.locator('rect')).toHaveAttribute('fill', violet);
  await expect(ring).toHaveAttribute('r', '25');
  await expect(ring).toHaveAttribute('stroke-width', '10.5');
  await expect(ring).toHaveAttribute('stroke', cream);
  await expect(dot).toHaveAttribute('r', '9');
  await expect(dot).toHaveAttribute('fill', ink);

  const phone = await (await request.get('/apple-touch-icon.png')).body();
  expect(
    await sample(page, phone, {
      corner: [2, 2],
      outside: [150, 90],
      ring: [135, 90],
      inside: [115, 90],
      dot: [90, 90],
    }),
  ).toEqual({
    size: [180, 180],
    corner: violet,
    outside: violet,
    ring: cream,
    inside: violet,
    dot: ink,
  });
});

test('the link preview shows the mark with its hot pink dot', async ({ page, request }) => {
  const preview = await (await request.get('/og-image.png')).body();
  expect(
    await sample(page, preview, {
      background: [600, 600],
      logo: [313, 139],
      ring: [1070, 83],
      dot: [1070, 315],
    }),
  ).toEqual({ size: [1200, 630], background: cream, logo: pink, ring: wash, dot: pink });
});

// A mail app that darkens the card by itself keeps the picture, so the dark letters have a white edge.
for (const [name, letters, edge] of [
  ['logo.png', ink, '#ffffff'],
  ['logo-dark.png', cream, 'clear'],
] as const) {
  test(`the emails' ${name} has the logo's colours on a clear background`, async ({
    page,
    request,
  }) => {
    const picture = await (await request.get('/mail/' + name)).body();
    expect(
      await sample(page, picture, {
        background: [2, 2],
        letter: [166, 45],
        dot: [187, 45],
        edge: [213, 45],
      }),
    ).toEqual({ size: [216, 93], background: 'clear', letter: letters, dot: pink, edge });
  });
}

for (const [name, letters] of [
  ['oggio.png', ink],
  ['oggio-dark.png', cream],
] as const) {
  test(`the README's ${name} has the logo's colours on a clear background`, async ({ page }) => {
    const picture = await readFile('../docs/assets/' + name);
    expect(
      await sample(page, picture, { background: [2, 2], letter: [50, 182], dot: [650, 174] }),
    ).toEqual({ size: [768, 360], background: 'clear', letter: letters, dot: pink });
  });
}
