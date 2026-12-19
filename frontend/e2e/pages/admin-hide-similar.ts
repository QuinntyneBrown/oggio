import type { Locator, Page } from '@playwright/test';

/** "Hide similar" on a row of Events (L2-404). */
export class HideSimilarDialog {
  constructor(readonly page: Page) {}
  /** The dialog opened from the event titled `title`. */
  for(title: string) {
    return this.page.getByRole('dialog', { name: 'Hide events like “' + title + '”' });
  }
  titles(dialog: Locator) {
    return dialog.getByRole('checkbox');
  }
  title(dialog: Locator, title: string) {
    return dialog.getByRole('checkbox', { name: new RegExp('^' + title) });
  }
  says(dialog: Locator, words: string | RegExp) {
    return dialog.getByText(words);
  }
  button(dialog: Locator, name: string) {
    return dialog.getByRole('button', { name, exact: true });
  }
  choose(dialog: Locator, name: string) {
    return this.button(dialog, name).click();
  }
}
