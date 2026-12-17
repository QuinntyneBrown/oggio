import AxeBuilder from '@axe-core/playwright';
import type { Locator, Page } from '@playwright/test';

/** Lists axe violations by rule, with the failing targets, so a failure names what to fix. */
export async function accessibilityIssues(page: Page) {
  // Sample the settled foreground and background, not a frame of a toast or route fade.
  // Do not wait for progress indicators or long-running animations.
  await page.evaluate(async () => {
    const entering = document.getAnimations().filter((animation) => {
      const duration = animation.effect?.getComputedTiming().endTime;
      return animation.playState === 'running' && typeof duration === 'number' && duration <= 1000;
    });
    await Promise.allSettled(entering.map((animation) => animation.finished));
  });
  // The apps have no frames, so run axe in the page. The default mode opens a second page
  // and loads axe there again to finish each report. Only violations are read below.
  const results = await new AxeBuilder({ page })
    .setLegacyMode()
    .options({ resultTypes: ['violations'] })
    .analyze();
  return results.violations.map((rule) => [
    rule.id,
    rule.nodes.map((node) => [node.target, node.failureSummary]),
  ]);
}

/** Options too long for their box once chosen, which a select cuts off without a sign. */
export function cutOptions(selects: Locator) {
  return selects.evaluateAll((boxes) =>
    boxes.flatMap((box) => {
      const select = box as HTMLSelectElement;
      const style = getComputedStyle(select);
      const brush = new OffscreenCanvas(1, 1).getContext('2d')!;
      brush.font = `${style.fontWeight} ${style.fontSize} ${style.fontFamily}`;
      const room =
        select.clientWidth - parseFloat(style.paddingLeft) - parseFloat(style.paddingRight);
      return Array.from(select.options, (option) => option.text)
        .map((words) => ({ words, needed: brush.measureText(words).width }))
        .filter(({ needed }) => needed > room + 1)
        .map(({ words, needed }) => `${words}: ${needed.toFixed(0)} in ${room.toFixed(0)} px`);
    }),
  );
}

export interface Motion {
  /** The id, first class or tag of the element that moved. */
  element: string;
  duration: number;
  easing: string;
  /** A spinner or skeleton, which reports status and is not an entrance. */
  loops: boolean;
  /** The CSS properties that change, such as `opacity` or `translate`. */
  changes: string[];
}

/**
 * Locators every screen shares. Each Page Object adds the locators and actions of its own
 * screen, so a spec reads which screen it is on from the object it uses.
 */
export abstract class Screen {
  constructor(readonly page: Page) {}

  /** Reserve room at the bottom edge, as an iPhone does for its home bar. */
  async setSafeArea(bottom: number) {
    const session = await this.page.context().newCDPSession(this.page);
    await session.send('Emulation.setSafeAreaInsetsOverride', { insets: { bottom } });
  }
  heading(name: string) {
    return this.page.getByRole('heading', { name, exact: true });
  }
  link(name: string) {
    return this.page.getByRole('link', { name, exact: true });
  }
  button(name: string) {
    return this.page.getByRole('button', { name, exact: true });
  }
  radio(name: string) {
    return this.page.getByRole('radio', { name, exact: true });
  }
  /** Text that matches exactly, such as a sentence of copy. */
  text(value: string) {
    return this.page.getByText(value, { exact: true });
  }
  get main() {
    return this.page.getByRole('main');
  }
  get alert() {
    return this.page.getByRole('alert');
  }
  /** Status messages with something to say. Some regions wait empty so a change is heard. */
  get status() {
    return this.page.getByRole('status').filter({ hasText: /\S/ });
  }
  /** The heading each route moves focus to when it opens. */
  get title() {
    return this.page.getByRole('heading', { level: 1 });
  }
  /** Visible fields with no label of their own. A placeholder goes away, so it does not count. */
  unlabelledFields() {
    return this.page.evaluate(() =>
      Array.from(document.querySelectorAll<HTMLInputElement>('input, select, textarea'))
        .filter((field) => field.type !== 'hidden' && field.checkVisibility())
        .filter((field) => {
          const ids = field.getAttribute('aria-labelledby')?.split(' ') ?? [];
          const named = ids.map((id) => document.getElementById(id)?.textContent).join('');
          const labels = Array.from(field.labels ?? [], (label) => label.textContent).join('');
          return !(field.ariaLabel || named || labels).trim();
        })
        .map((field) => field.outerHTML.slice(0, 120)),
    );
  }
  /** Ids in `aria-describedby` that point at nothing, left behind by a message that has gone. */
  brokenDescriptions() {
    return this.page.evaluate(() =>
      Array.from(document.querySelectorAll('[aria-describedby]')).flatMap((element) =>
        element
          .getAttribute('aria-describedby')!
          .split(' ')
          .filter((id) => !document.getElementById(id)?.textContent?.trim()),
      ),
    );
  }
  /** The name of what has keyboard focus, or where focus went if nothing in a dialog has it. */
  focusName() {
    return this.page.evaluate(() => {
      const active = document.activeElement as HTMLElement | null;
      const top = [...document.querySelectorAll('dialog[open]')].at(-1);
      if (!active || !top?.contains(active)) return 'outside the dialog';
      const field = active as HTMLInputElement;
      const label = field.labels?.[0]?.textContent ?? active.closest('label')?.textContent;
      return (active.ariaLabel ?? label ?? active.innerText ?? active.tagName)
        .replace(/\s+/g, ' ')
        .trim();
    });
  }
  /** Press Tab, or Shift+Tab, and report each stop. */
  async tabStops(count: number, key: 'Tab' | 'Shift+Tab' = 'Tab') {
    const stops: string[] = [];
    for (let i = 0; i < count; i++) {
      await this.page.keyboard.press(key);
      stops.push(await this.focusName());
    }
    return stops;
  }
  useDeviceTheme(colorScheme: 'light' | 'dark') {
    return this.page.emulateMedia({ colorScheme });
  }
  /** Record every animation and transition from the next page load. Call before opening a page. */
  recordMotion() {
    return this.page.addInitScript(() => {
      const log: Motion[] = [];
      Object.assign(window, { motionLog: log });
      const name = (target: EventTarget | null) =>
        (target as Element).id || (target as Element).classList[0] || (target as Element).localName;
      addEventListener('animationstart', (event) => {
        const running = (event.target as Element)
          .getAnimations()
          .find((item) => (item as CSSAnimation).animationName === event.animationName);
        const effect = running?.effect as KeyframeEffect | undefined;
        const { duration, iterations } = effect?.getComputedTiming() ?? {};
        const frames = effect?.getKeyframes() ?? [];
        const fixed = ['offset', 'computedOffset', 'easing', 'composite'];
        log.push({
          element: name(event.target),
          duration: Number(duration),
          easing: String(frames[0]?.easing),
          loops: iterations === Infinity,
          changes: [...new Set(frames.flatMap(Object.keys))].filter((key) => !fixed.includes(key)),
        });
      });
      addEventListener('transitionrun', (event) => {
        const changes = [event.propertyName];
        log.push({ element: name(event.target), duration: 0, easing: '', loops: false, changes });
      });
    });
  }
  /** What has reported moving since the last call. An animation reports itself a frame after it starts. */
  motion() {
    return this.page.evaluate(() =>
      (window as unknown as { motionLog: Motion[] }).motionLog.splice(0),
    );
  }
  /** The animation and transition styles of an open element, found by id or class. */
  motionStyle(element: string) {
    return this.page.evaluate((name) => {
      const shown = Array.from(document.querySelectorAll<HTMLElement>(`#${name}, .${name}`)).find(
        (el) => el.checkVisibility(),
      );
      if (!shown) return null;
      const { animationName, transitionProperty, transitionDuration } = getComputedStyle(shown);
      const moves = transitionDuration.split(', ').some((time) => parseFloat(time) > 0);
      return { animation: animationName, transition: moves ? transitionProperty : 'none' };
    }, element);
  }
  /** How the browser paints each CSS colour value, such as `var(--sun)`, in the current theme. */
  paint(values: string[]) {
    return this.page.evaluate((list) => {
      const probe = document.body.appendChild(document.createElement('i'));
      const painted = list.map((value) => {
        probe.style.color = 'rgb(1, 2, 3)';
        probe.style.color = value;
        return getComputedStyle(probe).color;
      });
      probe.remove();
      return painted;
    }, values);
  }
  /** The ring and dot of every Oggio logo in view. */
  logos() {
    return this.page
      .getByRole('img', { name: /^Oggio(, Today)?$/ })
      .filter({ visible: true })
      .evaluateAll((marks) =>
        // The page may replace a logo after it is found. One that has left has no colours to read.
        marks
          .filter((mark) => mark.isConnected)
          .map((mark) => ({
            ring: getComputedStyle(mark.querySelector('.mark__ring')!).stroke,
            dot: getComputedStyle(mark.querySelector('.mark__dot')!).fill,
          })),
      );
  }
  colourScheme() {
    return this.page.evaluate(() => getComputedStyle(document.documentElement).colorScheme);
  }
  /** The colour a token resolves to in the current theme, as `#rrggbb`. */
  colour(token: string) {
    return this.page.evaluate((name) => {
      const probe = document.body.appendChild(document.createElement('i'));
      probe.style.color = `var(${name})`;
      const rgb = getComputedStyle(probe).color.match(/\d+/g)!.slice(0, 3);
      probe.remove();
      return '#' + rgb.map((part) => Number(part).toString(16).padStart(2, '0')).join('');
    }, token);
  }
  /** Bundled typefaces the page has finished loading, with their `font-display`. */
  fonts() {
    return this.page.evaluate(async () => {
      await document.fonts.ready;
      return Array.from(document.fonts)
        .filter((face) => face.status === 'loaded')
        .map((face) => face.family.replace(/["']/g, '') + ' ' + face.display)
        .sort();
    });
  }
  /** Visible text that breaks L2-078.2: Fredoka 500/600 headings, DM Sans 400/500/600 text. */
  async typeProblems() {
    const weights: Record<string, number[]> = { Fredoka: [500, 600], 'DM Sans': [400, 500, 600] };
    const type = await this.type();
    if (!type.length) return ['No text is visible.'];
    return type.filter(
      ({ family, weight, heading }) =>
        !weights[family]?.includes(weight) || (heading && family !== 'Fredoka'),
    );
  }
  /**
   * Every visible button and link that uses the shared button style, with whatever breaks
   * L2-078.3 or the 44px target of L2-089.1. Tiles are square-cornered answers, not pills.
   */
  buttons() {
    return this.page.evaluate(async () => {
      await document.fonts.ready;
      // A dialog grows as it opens, so measure it at rest. A busy spinner never ends.
      const entering = document
        .getAnimations()
        .filter((animation) => Number(animation.effect?.getComputedTiming().endTime) <= 1000);
      await Promise.allSettled(entering.map((animation) => animation.finished));
      return Array.from(document.querySelectorAll<HTMLElement>('.btn, .pill'))
        .filter((button) => button.checkVisibility())
        .map((button) => {
          const style = getComputedStyle(button);
          const { width, height } = button.getBoundingClientRect();
          const has = (name: string) => button.classList.contains(name);
          const small = has('btn--sm') || has('small') || has('btn--icon');
          const variant = ['primary', 'accent', 'ghost', 'danger', 'danger-quiet', 'link'].find(
            (name) => has('btn--' + name) || has(name),
          );
          return {
            name: (button.ariaLabel || button.innerText).trim(),
            kind: (variant ?? 'secondary') + (small ? ' small' : ''),
            problems: [
              ...(style.fontSize === '15px' ? [] : ['label ' + style.fontSize]),
              ...(style.fontWeight === '600' ? [] : ['weight ' + style.fontWeight]),
              ...(height >= (small ? 44 : 48) - 0.01 ? [] : ['height ' + height]),
              ...(width >= 44 - 0.01 ? [] : ['width ' + width]),
              ...(has('btn--tile') || parseFloat(style.borderTopLeftRadius) >= height / 2
                ? []
                : ['corners ' + style.borderTopLeftRadius]),
            ],
          };
        });
    });
  }
  /** The typeface and weight of every element that draws its own text. */
  type() {
    return this.page.evaluate(() =>
      Array.from(document.body.querySelectorAll<HTMLElement>('*')).flatMap((element) => {
        const text = Array.from(element.childNodes)
          .filter((node) => node.nodeType === Node.TEXT_NODE)
          .map((node) => node.textContent!.trim())
          .join(' ')
          .trim();
        if (!text || !element.checkVisibility()) return [];
        const style = getComputedStyle(element);
        return [
          {
            text: text.slice(0, 60),
            heading: !!element.closest('h1, h2, h3, h4, h5, h6'),
            family: style.fontFamily.split(',')[0].replace(/["']/g, ''),
            weight: Number(style.fontWeight),
          },
        ];
      }),
    );
  }
  /** The status the current site gives its own page for an API path, with its cookies. */
  apiStatus(path: string) {
    return this.page.evaluate(async (url) => (await fetch(url)).status, path);
  }
  accessibilityIssues() {
    return accessibilityIssues(this.page);
  }
}
