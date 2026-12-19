import type { Locator } from '@playwright/test';
import { AdminSwipePage } from './admin-swipe';

/** "Generate image" on one row of a list or on the Swipe card (L2-410). */
export class InlineImage {
  /** "Generate image", "Regenerate image" or "Generating…". */
  readonly make: Locator;
  readonly save: Locator;
  readonly drop: Locator;
  readonly status: Locator;
  readonly alert: Locator;
  /** The picture the row or the card shows: its cover, or a preview. */
  readonly shown: Locator;
  constructor(
    readonly root: Locator,
    /** The place the picture shows in: a row's thumbnail or the card's photo. */
    readonly place: Locator,
  ) {
    this.make = root.locator('.make');
    this.save = root.getByRole('button', { name: /^Save image/ });
    this.drop = root.getByRole('button', { name: /^Discard/ });
    this.status = root.getByRole('status');
    this.alert = root.getByRole('alert');
    this.shown = place.locator('img');
  }
  generate() {
    return this.make.click();
  }
  keep() {
    return this.save.click();
  }
  discard() {
    return this.drop.click();
  }
}

/** The Events list and its Swipe view, with the image control on each row and on the card. */
export class AdminInlineImagePage extends AdminSwipePage {
  readonly controls = this.main.locator('og-inline-image');
  /** Controls that sit inside a link, where a press would also open the event. There should be none. */
  readonly controlsInLinks = this.main.locator('a og-inline-image');
  readonly onCard = new InlineImage(
    this.card.locator('og-inline-image'),
    this.card.locator('.photo'),
  );
  /** The pictures of the cards behind, nearest first. */
  readonly behindPictures = this.behind.locator('img');

  row(title: string) {
    return this.events.filter({ has: this.page.getByText(title, { exact: true }) });
  }
  onRow(title: string) {
    const row = this.row(title);
    return new InlineImage(row.locator('og-inline-image'), row.locator('.thumbnail'));
  }
  rowHeight(title: string) {
    return this.row(title).evaluate((row) => row.getBoundingClientRect().height);
  }
  /** A key pressed with the focus on one of the control's buttons. */
  async keyOn(button: Locator, key: string) {
    await button.focus();
    await this.page.keyboard.press(key);
  }
  /** Takes the focus off whatever holds it. */
  leaveFocus() {
    return this.page.evaluate(() => (document.activeElement as HTMLElement | null)?.blur());
  }
  scrollToStart() {
    return this.page.evaluate(() => window.scrollTo(0, 0));
  }
}
