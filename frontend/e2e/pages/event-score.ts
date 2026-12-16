import type { Locator, Page } from '@playwright/test';

/** The score beside a family's event, and the breakdown it opens. */
export class EventScorePage {
  constructor(private page: Page) {}

  /** The score button inside an event, named as a screen reader announces it. */
  score(within: Locator, name: string) {
    return within.getByRole('button', { name, exact: true });
  }
  mark(score: Locator) {
    return score.locator('svg');
  }
  get all() {
    return this.page.locator('og-event-score');
  }
  get breakdown() {
    return this.page.getByRole('dialog', { name: 'Oggio score' });
  }
  get images() {
    return this.breakdown.locator('img, [role="img"]');
  }
  get factors() {
    return this.breakdown.getByRole('listitem');
  }
  bar(rating: number) {
    return this.breakdown.getByRole('img', { name: `${rating} out of 100`, exact: true });
  }
  text(words: string | RegExp) {
    return this.breakdown.getByText(words);
  }
  async open(score: Locator) {
    await score.click();
    await this.breakdown.waitFor();
  }
  async openWithKey(score: Locator, key: 'Enter' | 'Space') {
    await score.press(key);
    await this.breakdown.waitFor();
  }
  /** A tap on the short word lands on the score's target, which covers it. */
  async openFromWord(within: Locator, word: string) {
    const box = (await within.getByText(word, { exact: true }).boundingBox())!;
    await this.page.mouse.click(box.x + box.width / 2, box.y + box.height / 2);
    await this.breakdown.waitFor();
  }
  close() {
    return this.page.keyboard.press('Escape');
  }
}
