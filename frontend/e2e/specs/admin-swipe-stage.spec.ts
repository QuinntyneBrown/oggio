// Acceptance Test
// Traces to: L2-411
// Description: The Swipe card's stack, glow and burst are drawn with Three.js on WebGPU or WebGL, or with CSS when neither starts, and Swipe works the same in all three.
// The WebGL and WebGPU checks need a browser with a graphics card, and skip without one. A headless
// browser draws with the processor, which the stage refuses. To run them on a Mac, start Chromium
// with --use-angle=metal --enable-unsafe-webgpu --enable-features=WebGPU.
import { expect, test } from '../fixtures/admin-films';
import { appearances } from '../fixtures/reflow';

test.beforeEach(({ api }) => {
  Object.assign(api.data, {
    today: '2026-06-13',
    activities: [],
    facts: Object.fromEntries(
      api.data.events.map(({ id }) => [id, { activity: [], startTime: '10:00', price: 0 }]),
    ),
  });
  api.tags = {
    'restaurant/1': ['Date Night', 'Rainy day', '18+'],
    'restaurant/2': ['Date Night', 'Rainy day'],
    'restaurant/3': ['Date Night'],
  };
  api.tagStyles = {
    'date night': { colour: 'rose', meaning: 'An evening for two' },
    'rainy day': { colour: 'sky', meaning: '' },
  };
});

/** The heart of L2-407 to L2-409, which holds whatever draws the stage. */
async function tagsAndUndoes(stage: import('../pages/admin-swipe-stage').AdminSwipeStagePage) {
  await stage.choose('Date Night');
  await stage.swipeRight();
  await expect(stage.message).toHaveText('Tagged Date Night');
  await expect(stage.cardTitle).toHaveText('Family print workshop');
  await stage.key('<');
  await expect(stage.cardTitle).toHaveText('Lantern parade');
  await stage.key('u');
  await expect(stage.cardTitle).toHaveText('Family print workshop');
  await expect(stage.behind).toHaveCount(2);
  await expect(stage.tally).toHaveText('1 tagged · 0 skipped');
}

test('with neither WebGPU nor WebGL, CSS draws the stack and the glow', async ({ stage }) => {
  await stage.noGraphics();
  await stage.open('/events?view=swipe');
  await expect(stage.settled).toBeVisible();
  expect(await stage.renderer()).toBe('css');
  await expect(stage.canvas).toHaveCount(0);
  await expect(stage.behind.first()).toBeVisible();
  await tagsAndUndoes(stage);
  expect(await stage.bursts()).toBe(0);
});

test('graphics drawn by the processor are refused, and Three.js is not fetched for them', async ({
  stage,
}) => {
  await stage.softwareGraphics();
  await stage.open('/events');
  await expect(stage.events).toHaveCount(5);
  const asked = stage.scripts();
  await stage.show('Swipe');
  await expect(stage.settled).toBeVisible();
  expect(await stage.renderer()).toBe('css');
  await expect(stage.canvas).toHaveCount(0);
  // Only the small part that asks what the browser can draw.
  expect(asked.size).toBe(1);
  await tagsAndUndoes(stage);
});

test('graphics that take over 5 seconds to start leave the CSS, and Swipe works meanwhile', async ({
  stage,
}) => {
  await stage.stalledGraphics();
  await stage.open('/events?view=swipe');
  // Nothing waits for the graphics.
  await stage.choose('Date Night');
  await stage.swipeRight();
  await expect(stage.cardTitle).toHaveText('Family print workshop');
  await expect(stage.settled).toBeHidden();
  await expect(stage.settled).toBeVisible({ timeout: 8000 });
  expect(await stage.renderer()).toBe('css');
  await expect(stage.canvas).toHaveCount(0);
  await expect(stage.behind.first()).toBeVisible();
});

test('graphics the browser takes away after they start hand back to CSS', async ({ stage }) => {
  test.skip(!(await stage.can()).webgl, 'This browser has no WebGL 2.');
  await stage.noWebGpu();
  await stage.open('/events?view=swipe');
  await expect(stage.settled).toBeVisible();
  expect(await stage.renderer()).toBe('webgl');
  await stage.loseGraphics();
  await expect.poll(() => stage.renderer()).toBe('css');
  await expect(stage.canvas).toHaveCount(0);
  await expect(stage.behind.first()).toBeVisible();
  await tagsAndUndoes(stage);
});

test('with WebGL and no WebGPU, Three.js draws on WebGL behind an ordinary card', async ({
  stage,
}) => {
  test.skip(!(await stage.can()).webgl, 'This browser has no WebGL 2.');
  const errors = stage.errors();
  await stage.noWebGpu();
  await stage.open('/events?view=swipe');
  await expect(stage.settled).toBeVisible();
  expect(await stage.renderer()).toBe('webgl');
  // The canvas is decoration: not read out, not clickable, not focusable.
  await expect(stage.canvas).toHaveCount(1);
  await expect(stage.canvas).toHaveAttribute('aria-hidden', 'true');
  expect(await stage.canvasStyle()).toEqual({ pointerEvents: 'none', tabIndex: -1 });
  // The graphics draw the stack, so the CSS one stands down. The card itself is page content.
  await expect(stage.behind.first()).toBeHidden();
  await expect(stage.cardTitle).toHaveText('Seashore safari');
  await expect(stage.picture).toBeVisible();
  await tagsAndUndoes(stage);
  // A tagging swipe plays a burst.
  expect(await stage.bursts()).toBe(1);
  // Closing Swipe frees the graphics.
  await stage.show('List');
  await expect(stage.canvas).toHaveCount(0);
  expect(errors).toEqual([]);
});

test('with WebGPU, Three.js draws on WebGPU', async ({ stage }) => {
  test.skip(!(await stage.can()).webgpu, 'This browser has no WebGPU adapter.');
  await stage.open('/events?view=swipe');
  await expect(stage.settled).toBeVisible();
  expect(await stage.renderer()).toBe('webgpu');
  await expect(stage.canvas).toHaveCount(1);
  await tagsAndUndoes(stage);
});

test('Three.js is fetched the first time Swipe opens, and not before', async ({ stage }) => {
  const asked = stage.scripts();
  await stage.open('/events');
  await expect(stage.events).toHaveCount(5);
  await stage.open('/sources');
  await stage.open('/events');
  await expect(stage.events).toHaveCount(5);
  const before = new Set(asked);
  await stage.show('Swipe');
  await expect(stage.settled).toBeVisible();
  const fetched = [...asked].filter((script) => !before.has(script));
  // The part that asks what the browser can draw, and Three.js itself where it can.
  expect(fetched.length).toBeGreaterThan(0);
  if ((await stage.renderer()) !== 'css') expect(fetched.length).toBeGreaterThan(1);
  // Back and forth fetches nothing more.
  const after = new Set(asked);
  await stage.show('List');
  await stage.show('Swipe');
  await expect(stage.settled).toBeVisible();
  expect([...asked].filter((script) => !after.has(script))).toEqual([]);
});

test('the glow takes the colour of the first picked tag, green with none, and red on a left drag', async ({
  stage,
}) => {
  await stage.view({ width: 1280, height: 900 }, appearances[0]);
  await stage.open('/events?view=swipe');
  await expect(stage.settled).toBeVisible();
  expect(await stage.glow()).toBeNull();
  let drag = await stage.drag(60);
  await expect.poll(() => stage.glow()).toBe('--color-success-fg');
  await drag.release();
  await expect.poll(() => stage.glow()).toBeNull();

  await stage.choose('Rainy day', 'Date Night');
  drag = await stage.drag(60);
  // Date Night comes first in the bar, so the glow is its rose.
  await expect.poll(() => stage.glow()).toBe('--color-tag-rose-fg');
  await drag.release();
  drag = await stage.drag(-60);
  await expect.poll(() => stage.glow()).toBe('--color-danger-fg');
  await drag.release();
  await expect(stage.cardTitle).toHaveText('Seashore safari');
});

test('with reduced motion nothing tilts, bursts or animates, and the next card shows at once', async ({
  stage,
}) => {
  await stage.view({ width: 1280, height: 900 }, appearances[0]);
  await stage.reducedMotion();
  await stage.watchViewChanges();
  await stage.open('/events');
  await stage.show('Swipe');
  await expect(stage.settled).toBeVisible();
  expect(await stage.viewChanges()).toBe(0);
  const drag = await stage.drag(60);
  await expect.poll(() => stage.cardTransform()).toBe('translateX(60px) rotate(0deg)');
  await drag.release();
  await stage.choose('Date Night');
  await stage.swipeRight();
  await expect(stage.cardTitle).toHaveText('Family print workshop');
  expect(await stage.bursts()).toBe(0);
});

test('the change between List and Swipe is animated where the browser can', async ({ stage }) => {
  await stage.watchViewChanges();
  await stage.open('/events');
  test.skip(!(await stage.canAnimateViews()), 'This browser has no view transitions.');
  await stage.show('Swipe');
  await expect(stage.settled).toBeVisible();
  expect(await stage.viewChanges()).toBe(1);
  await stage.show('List');
  await expect(stage.events).toHaveCount(5);
  expect(await stage.viewChanges()).toBe(2);
});

test('a picture the graphics cannot read leaves a plain card, and nothing fails', async ({
  stage,
}) => {
  test.skip(!(await stage.can()).webgl, 'This browser has no WebGL 2.');
  const errors = stage.errors();
  await stage.breakPicture('p1');
  await stage.open('/events?view=swipe');
  await expect(stage.settled).toBeVisible();
  expect(await stage.renderer()).not.toBe('css');
  await tagsAndUndoes(stage);
  expect(errors).toEqual([]);
});

test('the graphics take their colours from the theme and draw at no more than twice the base density', async ({
  stage,
}) => {
  test.skip(!(await stage.can()).webgl, 'This browser has no WebGL 2.');
  await stage.denseScreen();
  await stage.view({ width: 1280, height: 900 }, appearances[0]);
  await stage.open('/events?view=swipe');
  await expect(stage.settled).toBeVisible();
  expect(await stage.density()).toBeLessThanOrEqual(2);
  const light = await stage.surfaces();
  expect(light.drawn).toBe(light.theme);
  // The theme changes under the open page, and the graphics follow.
  await stage.view({ width: 1280, height: 900 }, appearances[1]);
  await expect.poll(async () => (await stage.surfaces()).drawn).not.toBe(light.drawn);
  const dark = await stage.surfaces();
  expect(dark.drawn).toBe(dark.theme);
});
