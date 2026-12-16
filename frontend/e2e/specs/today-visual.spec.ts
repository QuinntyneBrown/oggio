// Acceptance Test
// Traces to: L2-032, L2-033, L2-034, L2-035, L2-036, L2-037, L2-073, L2-074, L2-038, L2-078, L2-079, L2-080, L2-082, L2-083, L2-084, L2-085, L2-086, L2-236, L2-237, L2-238, L2-239
// Description: Today matches its mock visuals in every state across themes and viewports.
import { expect, test } from '../fixtures/pages';
import { expectMock, visualOptions } from '../fixtures/visual';
import { messages, openToday, states } from '../fixtures/today';

const review = process.env['TODAY_REVIEW'];
const viewports = review
  ? [
      [320, 680],
      [360, 780],
      [390, 844],
      [575, 820],
      [576, 820],
      [600, 900],
      [640, 450], // 1280 × 900 at 200% zoom
      [767, 900],
      [768, 900],
      [800, 1024],
      [844, 390],
      [991, 800],
      [992, 800],
      [1024, 768],
      [1199, 900],
      [1200, 900],
      [1280, 900],
      [1440, 1000],
      [1600, 1000],
      [1920, 1080],
    ]
  : [
      [360, 780],
      [1280, 900],
      // The four review sizes of the layout shells (#23, #25).
      [390, 844],
      [768, 1024],
      [1024, 768],
      [1440, 900],
    ];

test.use(visualOptions);

for (const state of states) {
  for (const [width, height] of viewports) {
    for (const theme of ['light', 'dark'] as const) {
      // Without the review flag, phones and tablets in portrait run light, wider screens dark.
      if (!review && theme !== (width < 992 ? 'light' : 'dark')) continue;
      const id = `${state}-${width}-${theme}`;
      test(id, async ({ page, context, today }, testInfo) => {
        const reference = await context.newPage();
        for (const tab of [page, reference]) {
          await tab.setViewportSize({ width, height });
          await tab.emulateMedia({ colorScheme: theme });
        }
        const folder = messages.some((kind) => state === kind)
          ? 'notifications/today-toast'
          : 'pages/today';
        await openToday(page, state);
        if (state !== 'empty' && state !== 'loading' && state !== 'error') {
          // The rows load on idle. Wait for this fixture’s empty result before capturing the page.
          const rows = page.locator('og-today-carousels');
          await expect(rows).toBeAttached();
          await expect(rows.getByRole('group', { name: 'Finding more for today' })).toHaveCount(0);
        }
        await expectMock(
          page,
          reference,
          folder + '/' + state + '.html',
          testInfo,
          review ? { directory: 'today-review', id } : undefined,
        );
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
        if (width === 360 || width === 1280) {
          expect(await today.accessibilityIssues()).toEqual([]);
        }
      });
    }
  }
}
