// Acceptance Test
// Traces to: L2-033, L2-034, L2-236, L2-237, L2-240
// Description: Writes the shipped Today references from the app. Runs only with UPDATE_TODAY_REFERENCES=1.
import { test } from '../fixtures/pages';
import { writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { messages, openToday, states } from '../fixtures/today';
import { shipped } from '../fixtures/visual';

test.skip(
  !process.env['UPDATE_TODAY_REFERENCES'],
  'Set UPDATE_TODAY_REFERENCES=1 to write the references.',
);

// Loading and error keep their hand-made pages.
for (const state of states.filter((s) => s !== 'loading' && s !== 'error')) {
  test('write ' + state, async ({ page, today }) => {
    await page.setViewportSize({ width: 1280, height: 900 });
    await openToday(page, state);
    if (state !== 'empty') await today.waitForCarouselLayout();
    const { html, css } = await page.evaluate(() => {
      document.querySelectorAll('input').forEach((i) => i.toggleAttribute('checked', i.checked));
      const doc = document.documentElement.cloneNode(true) as HTMLElement;
      doc
        .querySelectorAll('script, link[rel="stylesheet"], link[rel="modulepreload"], base')
        .forEach((s) => s.remove());
      const link = document.createElement('link');
      link.rel = 'stylesheet';
      link.href = '../../assets/today-app.css';
      doc.querySelector('head')!.prepend(link);
      const css = [...document.styleSheets]
        .filter((sheet) => sheet.ownerNode instanceof HTMLLinkElement)
        .map((sheet) => [...sheet.cssRules].map((r) => r.cssText).join('\n'))
        .join('\n');
      return { html: '<!doctype html>\n' + doc.outerHTML + '\n', css: css + '\n' };
    });
    const folder = messages.some((kind) => kind === state)
      ? 'notifications/today-toast'
      : 'pages/today';
    writeFileSync(resolve(shipped, folder, state + '.html'), html);
    writeFileSync(resolve(shipped, 'assets/today-app.css'), css);
  });
}
