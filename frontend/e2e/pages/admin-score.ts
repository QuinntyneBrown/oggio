import type { Locator } from '@playwright/test';
import { AdminPage } from './admin';

/** One event's live score, breakdown and history. */
export class AdminScorePage extends AdminPage {
  readonly card = this.main.getByRole('region', { name: 'Live score' });
  readonly tabs = this.main.getByRole('navigation', { name: 'Event' });
  readonly imagesTab = this.tabs.getByRole('link', { name: 'Images' });
  readonly scoreTab = this.tabs.getByRole('link', { name: 'Score' });
  readonly eventsTab = this.page
    .getByRole('navigation', { name: 'Admin' })
    .getByRole('link', { name: 'Events' });
  readonly factors = this.main.getByRole('list').first().getByRole('listitem');
  readonly history = this.main.getByRole('list').last().getByRole('listitem');
  readonly rescore = this.button('Re-score now');
  readonly retryToast = this.button('Retry');
  readonly retry = this.button('Try again');
  readonly back = this.link('Return to Events');
  readonly skeletons = this.main.locator('og-skeleton');

  showScore() {
    return this.scoreTab.click();
  }
  showImages() {
    return this.imagesTab.click();
  }
  requestRescore() {
    return this.rescore.click();
  }
  retryRescore() {
    return this.retryToast.click();
  }
  reloadScore() {
    return this.retry.click();
  }
  returnToEvents() {
    return this.back.click();
  }

  readonly familiesSee = this.main.getByRole('region', { name: 'Families see' });
  readonly notice = this.main.getByRole('region', { name: /^The engine wants to/ });
  readonly sheet = this.page.getByRole('dialog', { name: 'Override score' });
  readonly override = this.button('Override score');
  readonly change = this.button('Change override');
  readonly revert = this.button('Revert to engine');
  readonly number = this.sheet.getByRole('textbox', { name: 'Score, 0 to 100' });
  readonly slider = this.sheet.getByRole('slider', { name: 'Score' });
  readonly reason = this.sheet.getByRole('textbox', { name: 'Why are you changing it?' });
  readonly cancel = this.sheet.getByRole('button', { name: 'Cancel' });
  readonly revertDialog = this.page.getByRole('alertdialog');

  readonly source = this.main.locator('.source');
  readonly cardLabel = this.card.getByText('Live score', { exact: true });
  readonly byAi = this.text('Ratings and reasons by AI');

  icons(part: Locator) {
    return part.locator('svg');
  }
  /** The colour of the round mark before each history entry. */
  historyMarks() {
    return this.history.evaluateAll((items) =>
      items.map((item) => getComputedStyle(item, '::before').backgroundColor),
    );
  }
  async noticeBoxes() {
    const [own, accept] = await this.noticeActions.all();
    return [await this.box(own), await this.box(accept)];
  }

  get noticeActions() {
    return this.notice.getByRole('button');
  }
  get sheetActions() {
    return this.sheet.locator('.dialog__panel');
  }
  setButton(number: number) {
    return this.sheet.getByRole('button', { name: `Set score to ${number}` });
  }
  openOverride() {
    return this.override.click();
  }
  openChange() {
    return this.change.click();
  }
  openOwn() {
    return this.notice.getByRole('button', { name: 'Set my own' }).click();
  }
  accept(number: number) {
    return this.notice.getByRole('button', { name: `Accept ${number}` }).click();
  }
  typeNumber(value: string) {
    return this.number.fill(value);
  }
  slide(key: 'ArrowLeft' | 'ArrowRight') {
    return this.slider.press(key);
  }
  typeReason(words: string) {
    return this.reason.fill(words);
  }
  save(number: number) {
    return this.setButton(number).click();
  }
  dismiss() {
    return this.cancel.click();
  }
  openRevert() {
    return this.revert.click();
  }
  keep(number: number) {
    return this.revertDialog.getByRole('button', { name: `Keep ${number}` }).click();
  }
  useEngine() {
    return this.revertDialog.getByRole('button', { name: 'Use the engine’s score' }).click();
  }

  override open(id = 'seashore') {
    return super.open(`/events/${id}/score`);
  }
}
