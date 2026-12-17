import type { Page } from '@playwright/test';
import { PlanEditor } from './plan-editor';
import { PrivacyDialog } from './privacy';
import { Screen } from './screen';

/** Accessible controls for all seven setup groups and obsolete links. */
export class SetupPage extends Screen {
  readonly plans: PlanEditor;
  readonly privacy: PrivacyDialog;

  constructor(page: Page) {
    super(page);
    this.plans = new PlanEditor(page);
    this.privacy = new PrivacyDialog(page);
  }

  open(key: string) {
    return this.page.goto('/setup/' + key);
  }
  /** A saved link to an individual question from the earlier Household screen. */
  edit(key: string) {
    return this.page.goto('/setup/' + key + '?from=household');
  }
  waitFor(key: string) {
    return this.page.waitForURL('**/setup/' + key);
  }
  question(text: string) {
    return this.heading(text);
  }
  /** How the question is set: its size, its lines, and any part hidden or covered. */
  questionLayout() {
    return this.title.evaluate(async (heading) => {
      await document.fonts.ready;
      const style = getComputedStyle(heading);
      const box = heading.getBoundingClientRect();
      const covered = Array.from(document.querySelectorAll<HTMLElement>('body *')).filter((el) => {
        if (el.contains(heading) || heading.contains(el) || !el.checkVisibility()) return false;
        const other = el.getBoundingClientRect();
        return (
          Math.min(box.right, other.right) - Math.max(box.left, other.left) > 1 &&
          Math.min(box.bottom, other.bottom) - Math.max(box.top, other.top) > 1
        );
      });
      return {
        size: parseFloat(style.fontSize),
        lines: Math.round(box.height / parseFloat(style.lineHeight)),
        problems: [
          ...covered.map((el) => 'overlaps ' + el.tagName.toLowerCase()),
          ...(heading.scrollWidth > heading.clientWidth + 1 ? ['cut off sideways'] : []),
          ...(heading.scrollHeight > heading.clientHeight + 8 ? ['cut off below'] : []),
          ...(box.left < 0 || box.right > innerWidth ? ['off the screen'] : []),
        ],
      };
    });
  }
  /** The numbered sections in the side panel, as assistive technology reads them. */
  get sectionList() {
    return this.aside.getByRole('listitem');
  }
  get currentSection() {
    return this.aside.locator('[aria-current="step"]');
  }
  /** "2/7" beside the progress bar, below LG. */
  get fraction() {
    return this.top.locator('.onboard__count');
  }
  scrollOffset() {
    return this.content.evaluate(
      (el) => window.scrollY + el.scrollTop + (el.parentElement?.scrollTop ?? 0),
    );
  }
  progressPercent() {
    return this.progress.evaluate(
      (el) =>
        (el.firstElementChild!.getBoundingClientRect().width / el.getBoundingClientRect().width) *
        100,
    );
  }
  /** The count at the foot of the large setup panel. */
  get count() {
    return this.aside.locator('.onboard__of');
  }
  get note() {
    return this.aside.getByText('Your answers save as you go.');
  }
  get appearance() {
    return this.aside.getByRole('radiogroup', { name: 'Appearance' });
  }
  /** The fill of each numbered circle beside the steps, with a tick in place of its number. */
  stepMarks() {
    return this.sectionList.evaluateAll((steps) =>
      steps.map((step) => {
        const mark = step.firstElementChild!;
        return {
          tick: !!mark.querySelector('svg'),
          fill: getComputedStyle(mark).backgroundColor,
        };
      }),
    );
  }
  /** The choices of a one-answer question, grouped into the rows they are drawn in. */
  choiceRows() {
    return this.content.locator('og-option-card').evaluateAll((cards) => {
      const rows = new Map<number, string[]>();
      for (const card of cards) {
        const box = card.firstElementChild!.getBoundingClientRect();
        const row = Math.round(box.top);
        rows.set(row, [...(rows.get(row) ?? []), card.textContent!.trim()]);
      }
      return [...rows.values()];
    });
  }
  get top() {
    return this.page.getByRole('navigation', { name: 'Setup' });
  }
  get wordmark() {
    return this.page.getByRole('img', { name: 'Oggio', exact: true });
  }
  get body() {
    return this.content.locator('.question-body');
  }
  get lead() {
    return this.content.locator('.question-lead');
  }
  /** The part of the page that scrolls, between the header row and the actions. */
  get pane() {
    return this.page.locator('.onboard__panes');
  }
  get workArea() {
    return this.content.locator('.children, .travel, .question-body > div:not(.wizard)');
  }
  get hint() {
    return this.footer.locator('.onboard__hint [hint]:not(:empty)');
  }
  sidewaysOverflow() {
    return this.page
      .locator('.onboard__col, .onboard__panes, .question-body, .onboard__bar')
      .evaluateAll((nodes) =>
        Math.max(...nodes.map((node) => node.scrollWidth - node.clientWidth)),
      );
  }
  scrollTo(edge: 'top' | 'bottom') {
    return this.page.evaluate((end) => {
      const area = document.querySelector('.onboard__panes')!;
      area.scrollTop = end ? area.scrollHeight : 0;
      scrollTo(0, end ? document.documentElement.scrollHeight : 0);
    }, edge === 'bottom');
  }
  /**
   * Wait for the app to draw its latest state. A radio is checked by the browser at once, but the
   * chip that lost the choice learns of it only when the app next renders.
   */
  rendered() {
    return this.page.evaluate(
      () => new Promise<void>((done) => requestAnimationFrame(() => setTimeout(done))),
    );
  }
  tab() {
    return this.page.keyboard.press('Tab');
  }
  key(name: 'ArrowLeft' | 'ArrowRight' | 'ArrowDown' | 'Space' | 'Enter' | 'Shift+Tab') {
    return this.page.keyboard.press(name);
  }
  get answer() {
    return this.page.getByRole('textbox');
  }
  get childCards() {
    return this.content.locator('button.summary');
  }
  get addChild() {
    return this.button('Add another child');
  }
  removeChild(name = 'this child') {
    return this.button('Remove ' + name);
  }
  get childPanel() {
    return this.content.locator('.card:not([hidden])');
  }
  get chevrons() {
    return this.childCards.locator('og-icon svg').filter({ visible: true });
  }
  get initials() {
    return this.childCards.locator('.initial');
  }
  async childLayout() {
    const summary = (await this.childCards.first().boundingBox())!;
    const panel = (await this.childPanel.boundingBox())!;
    return {
      listWidth: summary.width,
      beside: panel.x > summary.x + summary.width,
      below: panel.y >= summary.y + summary.height,
    };
  }
  get personName() {
    return this.page.getByRole('textbox', { name: 'First name', exact: true });
  }
  get years() {
    return this.content.getByRole('textbox', { name: /^How old is / });
  }
  get younger() {
    return this.button('One year younger');
  }
  get older() {
    return this.button('One year older');
  }
  get interestCount() {
    return this.content.locator('og-person-fields .count span:last-child');
  }
  async personBox() {
    return this.content.locator('og-person-fields').evaluate((form) => {
      const rect = (selector: string) => form.querySelector(selector)!.getBoundingClientRect();
      const name = rect('og-text-field input');
      const age = rect('.stepper');
      const details = rect('.details');
      return {
        gap: rect('.interests').top - details.bottom,
        nameWidth: name.width,
        blockWidth: details.width,
        row: Math.abs(name.y - age.y) < 1,
        height: age.height,
        heading: form.querySelectorAll('h1, h2, h3, h4').length,
        chipRows: new Set(
          Array.from(
            form.querySelectorAll('button[aria-pressed]'),
            (button) => button.getBoundingClientRect().top,
          ),
        ).size,
      };
    });
  }
  get firstName() {
    return this.page.getByRole('textbox', { name: 'Your first name', exact: true });
  }
  homeCards() {
    return this.content.locator('.option-card').evaluateAll((cards) =>
      cards.map((card) => {
        const box = card.getBoundingClientRect();
        const icon = card.querySelector('.option-card__icon svg')!;
        const tick = card.querySelector('.option-card__tick')!;
        const check = tick.getBoundingClientRect();
        return {
          height: box.height,
          icon: icon.getBoundingClientRect().height > 0 ? icon.innerHTML : '',
          upperRight: check.left > box.left + box.width / 2 && check.top < box.top + box.height / 2,
          tick: getComputedStyle(tick).color !== 'rgba(0, 0, 0, 0)',
        };
      }),
    );
  }
  get place() {
    return this.page.getByRole('textbox', { name: 'City or postal code' });
  }
  get continue() {
    return this.button('Continue');
  }
  get skip() {
    return this.button('Skip this question');
  }
  /** Returns to the previous question during first-time setup. */
  get previous() {
    return this.button('Back to the previous question');
  }
  /** Returns to Household without saving when changing an answer. */
  get back() {
    return this.button('Back');
  }
  /** A toggle button of a many-answer question, such as interests. */
  option(name: string) {
    return this.button(name);
  }
  get options() {
    return this.page.locator('button[aria-pressed]');
  }
  get pressed() {
    return this.page.getByRole('button', { pressed: true });
  }
  get more() {
    return this.button('More…');
  }
  /** The one-answer question as a whole, named by what it asks. */
  choices(name: string) {
    return this.content.getByRole('radiogroup', { name, exact: true });
  }
  /** The many-answer question as a whole. */
  interests(name: string) {
    return this.content.getByRole('group', { name, exact: true });
  }
  /** The question's own radios, not the Appearance switch beside the steps. */
  get radios() {
    return this.content.getByRole('radio');
  }
  slider(name?: string) {
    return this.page.getByRole('slider', name ? { name } : {});
  }
  get reachFigure() {
    return this.content.getByRole('figure');
  }
  carCards() {
    return this.content.locator('.cars label').evaluateAll((cards) =>
      cards.map((card) => {
        const box = card.getBoundingClientRect();
        const hint = card.querySelector('small')!;
        const style = getComputedStyle(card);
        const paint = new OffscreenCanvas(1, 1).getContext('2d')!;
        paint.fillStyle = style.getPropertyValue('--color-bg-inverse').trim();
        const ink = paint.fillStyle;
        paint.fillStyle = style.backgroundColor;
        return {
          top: box.top,
          height: box.height,
          description: hint.textContent?.trim(),
          visible: hint.getBoundingClientRect().height > 0,
          ink: ink === paint.fillStyle,
          icon: card.querySelector('.option-card__icon svg')!.innerHTML,
        };
      }),
    );
  }
  reachDrawing() {
    return this.reachFigure.evaluate((figure) => {
      const svg = figure.querySelector('svg')!;
      const [outline, fill, centre] = svg.querySelectorAll('circle');
      const range = figure.parentElement!.querySelector('input')!.getBoundingClientRect();
      return {
        toRight: figure.getBoundingClientRect().left >= range.right,
        hidden: svg.getAttribute('aria-hidden'),
        size: svg.getBoundingClientRect().width,
        weight: getComputedStyle(figure.querySelector('strong') ?? figure).fontWeight,
        centre: [...svg.querySelectorAll('circle')].every(
          (circle) => circle.cx.baseVal.value === 80 && circle.cy.baseVal.value === 80,
        ),
        dot: centre.r.baseVal.value,
        filled: [fill, centre].every((circle) => getComputedStyle(circle).fill !== 'none'),
        outer: outline.r.baseVal.value,
        dashed: getComputedStyle(outline).strokeDasharray !== 'none',
        radius: Number(fill.getAttribute('r')),
        displayed: parseFloat(getComputedStyle(fill).r),
        duration: getComputedStyle(fill).transitionDuration,
        property: getComputedStyle(fill).transitionProperty,
      };
    });
  }
  get travelValue() {
    return this.content.locator('output[for="travel-limit"]');
  }
  get travelTicks() {
    return this.content.locator('.ticks span');
  }
  async travelLayout() {
    return this.content.locator('[data-key="minutes"]').evaluate((element) => {
      const label = element.querySelector('label')!;
      const value = element.querySelector('output')!;
      const hint = element.querySelector('p')!;
      const track = element.querySelector('input')!.getBoundingClientRect();
      const scale = element.querySelector('.ticks')!.getBoundingClientRect();
      const marks = [...element.querySelectorAll('.ticks span')];
      const boxes = marks.map((mark) => mark.getBoundingClientRect());
      return {
        after: value.getBoundingClientRect().left > label.getBoundingClientRect().left,
        large:
          parseFloat(getComputedStyle(value).fontSize) >
          parseFloat(getComputedStyle(label).fontSize),
        positions: marks.map(
          (mark) => Math.round((parseFloat(getComputedStyle(mark).left) / scale.width) * 55) + 5,
        ),
        clear: boxes.every(
          (box, i) => box.top >= track.bottom && (!i || box.left >= boxes[i - 1].right + 4),
        ),
        quiet:
          hint.getBoundingClientRect().top >= track.bottom &&
          getComputedStyle(hint).backgroundColor !== 'rgba(0, 0, 0, 0)',
      };
    });
  }
  get progress() {
    return this.page.getByRole('progressbar');
  }
  get progressFill() {
    return this.progress.locator('span');
  }
  /** The sections of setup listed beside or above the question. */
  get sections() {
    return this.page.getByRole('listitem');
  }
  get useMyLocation() {
    return this.button('Use my location');
  }
  /** The box that stands in place of that button once the device is found. */
  get found() {
    return this.content.locator('.status-pill');
  }
  /** A link to another saved answer of the person being changed. */
  related(name: string) {
    return this.link(name);
  }
  /** Warns which saved people a new answer would remove. */
  get removalWarning() {
    return this.page.getByRole('status').filter({ hasText: 'under Everyone' });
  }
  get addPlan() {
    return this.button('Add a plan');
  }
  get finish() {
    return this.button('Finish');
  }
  get noPlans() {
    return this.button('No regular plans — finish');
  }

  // Layout parts measured against the space rules.
  get current() {
    return this.page.locator('h1.question');
  }
  get content() {
    return this.page.locator('.onboard__content');
  }
  /** The primary action keeps its place while its label changes during a save. */
  get primary() {
    return this.footer.locator('.busy-label button');
  }
  /** Privacy is left out: it changes no answer, so it stays available during a save. */
  get enabledControls() {
    return this.page.locator(
      '.onboard__col :is(button, input, select, textarea):enabled:not(og-privacy *)',
    );
  }
  async repeatSubmit() {
    await this.key('Enter');
    // Also exercise a second submit event delivered to the form, bypassing the disabled button.
    await this.primary.evaluate((button: HTMLButtonElement) => {
      button.click();
      button.form?.requestSubmit();
    });
  }
  get submit() {
    return this.page.locator('.onboard__bar button[type=submit]');
  }
  get aside() {
    return this.page.locator('.onboard__aside');
  }
  get footer() {
    return this.page.locator('.onboard__footer');
  }

  next() {
    return this.continue.click();
  }
  async enter(value: string) {
    await this.answer.fill(value);
    await this.next();
  }
  toggle(name: string) {
    return this.option(name).click();
  }
  async choose(name: string) {
    await this.toggle(name);
    await this.next();
  }
  async chooseRadio(name: string) {
    await this.radio(name).check();
    await this.next();
  }
  skipQuestion() {
    return this.skip.click();
  }
}
