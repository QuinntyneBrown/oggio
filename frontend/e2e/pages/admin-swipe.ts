import type { Locator } from '@playwright/test';
import { AdminTagFilterPage } from './admin-tag-filter';

/** The Swipe view of the Events list: one event at a time as a card (L2-407 to L2-411). */
export class AdminSwipePage extends AdminTagFilterPage {
  readonly viewSwitch = this.main.getByRole('radiogroup', { name: 'View' });
  readonly deck = this.main.getByRole('region', { name: 'Swipe through events' });
  readonly card = this.deck.locator('og-swipe-card article');
  readonly cardTitle = this.card.getByRole('heading', { level: 2 });
  readonly picture = this.card.locator('.photo img');
  readonly noPicture = this.card.getByText('No image yet');
  readonly lines = this.card.locator('.lines p');
  readonly cardTags = this.card.locator('og-tag-list');
  readonly noTags = this.card.getByText('No tags yet');
  readonly standing = this.card.locator('.standing');
  readonly details = this.card.getByRole('link', { name: /^Details/ });
  readonly site = this.card.getByRole('link', { name: /^Organiser site/ });
  readonly behind = this.deck.locator('.behind');
  readonly stamps = this.card.locator('.stamp');
  readonly progress = this.deck.locator('.progress__count');
  readonly bar = this.deck.getByRole('progressbar');
  readonly tally = this.deck.locator('.progress__tally');
  readonly tagBar = this.deck.getByRole('group', { name: 'Tags to add' });
  readonly picks = this.tagBar.getByRole('button');
  readonly saying = this.deck.locator('.bar__say');
  readonly newTag = this.deck.getByRole('textbox', { name: 'New tag' });
  readonly addNewTag = this.deck.getByRole('button', { name: 'Add', exact: true });
  readonly clearTags = this.deck.getByRole('button', { name: 'Clear tags', exact: true });
  readonly newTagProblem = this.deck.locator('.bar__problem');
  readonly message = this.deck.locator('.said__text');
  readonly messageUndo = this.deck.locator('.said').getByRole('button', { name: 'Undo' });
  readonly problem = this.deck.locator('.failed');
  readonly skip = this.deck.getByRole('button', { name: /^Skip / });
  readonly tag = this.deck.locator('.controls .go');
  readonly undoLast = this.deck.getByRole('button', { name: 'Undo last swipe' });
  readonly keysLine = this.deck.locator('.keys');
  readonly end = this.deck.locator('.end');
  readonly stage = this.deck.locator('.stage');
  readonly blank = this.main.locator('.blank-card');

  viewChoice(name: 'List' | 'Swipe') {
    return this.viewSwitch.getByRole('radio', { name, exact: true });
  }
  /** Opens the organiser's site from the card, in its new tab, and closes that tab. */
  async openSite() {
    const opened = this.page.context().waitForEvent('page');
    await this.site.click();
    await (await opened).close();
  }
  /** Chooses a view. */
  show(name: 'List' | 'Swipe') {
    return this.viewChoice(name).check();
  }
  pick(tag: string) {
    return this.tagBar.getByRole('button', { name: tag, exact: true });
  }
  async choose(...tags: string[]) {
    for (const tag of tags) await this.pick(tag).click();
  }
  async addTag(text: string) {
    await this.newTag.fill(text);
    await this.newTag.press('Enter');
  }
  act(name: string) {
    return this.deck.getByRole('button', { name, exact: true }).click();
  }
  /** A tab of the list: All, Needs images, Score review or Drafts. */
  tab(name: string) {
    return this.main.getByRole('tab', { name: new RegExp('^' + name + '\\b') });
  }
  /** A button of the page outside the deck, such as "Try again". */
  use(name: string) {
    return this.button(name).click();
  }
  /** A key pressed with the focus on the page, not in a control. */
  async key(key: string) {
    await this.page.evaluate(() => (document.activeElement as HTMLElement | null)?.blur());
    await this.page.keyboard.press(key);
  }
  /** A key pressed where the focus already is. */
  keyHere(key: string) {
    return this.page.keyboard.press(key);
  }
  /** The button under the card that does what a right swipe does. */
  swipeRight() {
    return this.tag.click();
  }
  /** "Undo" in the message a tagging swipe leaves. */
  undoFromMessage() {
    return this.messageUndo.click();
  }
  /** "Undo last swipe", under the card. */
  undo() {
    return this.undoLast.click();
  }
  openDetails() {
    return this.details.click();
  }
  selectTab(name: string) {
    return this.tab(name).click();
  }
  /** Drags the top card sideways by this many pixels and holds it there. `release` lets go once it has rested. */
  async drag(by: number, from: Locator = this.cardTitle) {
    // Hovering waits for the card to stop moving, and brings it into view.
    await from.hover();
    const { x, y, width, height } = (await from.boundingBox())!;
    const [startX, startY] = [x + width / 2, y + height / 2];
    await this.page.mouse.down();
    await this.page.mouse.move(startX + by / 2, startY, { steps: 4 });
    await this.page.mouse.move(startX + by, startY, { steps: 4 });
    return {
      release: async () => {
        // Longer than the card takes to count the pointer as stopped, so this is not a flick.
        await this.page.waitForTimeout(200);
        await this.page.mouse.up();
      },
    };
  }
  /** Flicks the top card: a short, fast drag let go while it is still moving. */
  flick(by: number) {
    return this.cardTitle.evaluate((title, by) => {
      const { x, y, width, height } = title.getBoundingClientRect();
      const [startX, clientY] = [x + width / 2, y + height / 2];
      const send = (type: string, clientX: number) =>
        title.dispatchEvent(
          new PointerEvent(type, { bubbles: true, pointerId: 7, button: 0, clientX, clientY }),
        );
      // A few milliseconds between the moves, held here so a busy page cannot stretch them into a slow drag.
      const wait = () => {
        const until = performance.now() + 6;
        while (performance.now() < until);
      };
      send('pointerdown', startX);
      wait();
      send('pointermove', startX + by / 2);
      wait();
      send('pointermove', startX + by);
      send('pointerup', startX + by);
    }, by);
  }
  renderer() {
    return this.stage.getAttribute('data-renderer');
  }
  reducedMotion() {
    return this.page.emulateMedia({ reducedMotion: 'reduce' });
  }
  back() {
    return this.page.goBack();
  }
}
