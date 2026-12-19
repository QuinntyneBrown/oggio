import { TodayPage } from './today';
import { expect } from '@playwright/test';

/** The section under today's picks: its states, rows and cards. */
export class TodayCarouselsPage extends TodayPage {
  readonly section = this.page.getByRole('region', { name: 'Everything else on today' });
  readonly placeholders = this.page.getByRole('group', { name: 'Finding more for today' });
  /** The first blank card of a row that is still loading. */
  blank(row: number) {
    return this.placeholders.locator('.placeholder').nth(row).locator('.skeleton--card').first();
  }
  readonly rows = this.section.getByRole('region');
  readonly weekAhead = this.link('See the week ahead');

  row(title: string) {
    return this.page.getByRole('region', { name: title, exact: true });
  }
  cards(title: string) {
    return this.row(title).getByRole('list').locator('a.card');
  }
  /** The link beside a card that opens the organiser's own listing (L2-300). */
  organiser(title: string) {
    return this.link(title + ' on the organiser’s site (opens in a new tab)');
  }
  items(title: string) {
    return this.row(title).getByRole('listitem');
  }
  /** Whether the row's one-line title is cut off. */
  titleIsCut(title: string) {
    return this.row(title)
      .getByRole('heading', { level: 3 })
      .evaluate((heading) => heading.scrollWidth > heading.clientWidth);
  }
  /** "See all" by the row's title (L2-136 criterion 2). */
  all(title: string) {
    return this.row(title).getByRole('link', { name: /^See all \d+ in / });
  }
  /** The round buttons over the row's edges, absent at either end (L2-136 criterion 6). */
  arrow(title: string, direction: 'back' | 'forward') {
    return this.button(direction === 'back' ? `Back through ${title}` : `More in ${title}`);
  }
  scrollRow(title: string, direction: 'back' | 'forward') {
    return this.arrow(title, direction).click();
  }
  async rowToEnd(title: string) {
    const forward = this.arrow(title, 'forward');
    await expect(async () => {
      if (await forward.isVisible()) await forward.click({ timeout: 500 });
      await expect(forward).toBeHidden({ timeout: 500 });
    }).toPass();
  }
  list(title: string) {
    return this.row(title).getByRole('list');
  }
  cardArt(title: string) {
    return this.cards(title).first().locator('.art');
  }
  /** Where a row's list begins and ends, and where its first card starts. */
  async edges(title: string) {
    const list = (await this.list(title).boundingBox())!;
    const card = (await this.cards(title).first().boundingBox())!;
    return { list: [list.x, list.x + list.width], card: card.x };
  }
  /** The left edge of the page's content. */
  async margin() {
    const heading = this.section.getByRole('heading', { level: 2 });
    return (await heading.boundingBox())!.x;
  }
  showRow(title: string) {
    return this.row(title).scrollIntoViewIfNeeded();
  }
  retry() {
    return this.section.getByRole('button', { name: 'Try again' }).click();
  }
  position(title: string) {
    return this.row(title)
      .getByRole('list')
      .evaluate((list) => list.scrollLeft);
  }
  cardWidth(title: string) {
    return this.cards(title)
      .first()
      .evaluate((card) => card.getBoundingClientRect().width);
  }
  /** Where the pick sits on the page. Clicking a control below it may scroll the window. */
  top(title: string) {
    return this.pick(title).evaluate((card) => card.getBoundingClientRect().top + scrollY);
  }
  expectNoSidewaysScroll() {
    return expect
      .poll(() =>
        this.page.evaluate(
          () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
        ),
      )
      .toBe(0);
  }
  async focusCard(title: string, index: number) {
    await this.cards(title).nth(index).focus();
  }

  /** Add up layout shifts that no input caused, from the start of the page. */
  watchLayoutShift() {
    return this.page.addInitScript(() => {
      const state = window as unknown as { shifted: number };
      state.shifted = 0;
      new PerformanceObserver((list) => {
        for (const entry of list.getEntries() as (PerformanceEntry & {
          value: number;
          hadRecentInput: boolean;
        })[])
          if (!entry.hadRecentInput) state.shifted += entry.value;
      }).observe({ type: 'layout-shift', buffered: true });
    });
  }
  restartLayoutShift() {
    return this.page.evaluate(() => ((window as unknown as { shifted: number }).shifted = 0));
  }
  layoutShift() {
    return this.page.evaluate(() => (window as unknown as { shifted: number }).shifted);
  }
}
